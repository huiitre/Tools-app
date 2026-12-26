using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Todolists.Application.Views;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Todolists;

// Contrat HTTP des todolists et de leurs todos, droits et cloisonnement entre utilisateurs.
// Chaque test travaille sur ses propres utilisateurs : la fixture est partagée par la classe.
public sealed class TodolistsTests : IClassFixture<ApiWebApplicationFactory>
{
    private const string TodolistModuleCode = "TODOLIST";

    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 1000;

    public TodolistsTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser(string role = "USER") =>
        factory.CreateClientForUser(
            Interlocked.Increment(ref nextUserId),
            new Dictionary<string, string> { [TodolistModuleCode] = role });

    private static async Task<TodolistView> CreateTodolist(HttpClient client, object body)
    {
        using var created = await client.PostAsJsonAsync("/todolists", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var todolists = await client.GetFromJsonAsync<List<TodolistView>>("/todolists");
        return todolists!.Last();
    }

    private static async Task<TodoView> CreateTodo(HttpClient client, long todolistId, object body)
    {
        using var created = await client.PostAsJsonAsync($"/todolists/{todolistId}/todos", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var todos = await client.GetFromJsonAsync<List<TodoView>>($"/todolists/{todolistId}/todos");
        return todos!.Last();
    }

    private static async Task<string?> ReadCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Les_todolists_refusent_un_appel_anonyme()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/todolists");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Un_utilisateur_sans_le_module_est_refuse()
    {
        using var client = factory.CreateClientForUser(999);

        using var response = await client.GetAsync("/todolists");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Un_lecteur_du_module_ne_peut_pas_lire_ses_todolists()
    {
        using var client = NewUser("READ_ONLY");

        using var response = await client.GetAsync("/todolists");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task La_creation_applique_les_valeurs_par_defaut_et_le_json_garde_ses_noms()
    {
        using var client = NewUser();

        using var created = await client.PostAsJsonAsync("/todolists", new { name = "Courses" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Empty(await created.Content.ReadAsByteArrayAsync());

        var json = await client.GetFromJsonAsync<JsonElement>("/todolists");
        var todolist = Assert.Single(json.EnumerateArray());
        Assert.Equal("Courses", todolist.GetProperty("name").GetString());
        Assert.True(todolist.GetProperty("active").GetBoolean());
        Assert.False(todolist.GetProperty("favorite").GetBoolean());
        Assert.Equal("#FFFFFF", todolist.GetProperty("colorHex").GetString());
        Assert.Equal(0, todolist.GetProperty("displayOrder").GetInt64());
        Assert.True(todolist.GetProperty("id").GetInt64() > 0);
    }

    [Fact]
    public async Task Les_todolists_sont_triees_par_ordre_d_affichage()
    {
        using var client = NewUser();
        await CreateTodolist(client, new { name = "B", displayOrder = 2 });
        await CreateTodolist(client, new { name = "A", displayOrder = 1 });

        var todolists = await client.GetFromJsonAsync<List<TodolistView>>("/todolists");

        Assert.Equal(["A", "B"], todolists!.Select(todolist => todolist.Name));
    }

    [Theory]
    [InlineData("{}", "NAME_REQUIRED")]
    [InlineData("""{"name":"  "}""", "NAME_REQUIRED")]
    [InlineData("""{"name":"Ko","colorHex":"bleu"}""", "COLOR_HEX_INVALID")]
    [InlineData("""{"name":"Ko","active":false,"favorite":true}""", "INACTIVE_TODOLIST_CANNOT_BE_FAVORITE")]
    public async Task Une_todolist_invalide_est_refusee_avec_son_code(string body, string code)
    {
        using var client = NewUser();

        using var response = await client.PostAsync(
            "/todolists", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await ReadCode(response));
    }

    [Fact]
    public async Task La_modification_est_partielle()
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Avant", colorHex = "#123456", displayOrder = 4 });

        using var response = await client.PatchAsJsonAsync($"/todolists/{todolist.Id}", new { name = "Après", favorite = true });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = Assert.Single((await client.GetFromJsonAsync<List<TodolistView>>("/todolists"))!);
        Assert.Equal(new TodolistView(todolist.Id, "Après", true, true, "#123456", 4, null), updated);
    }

    [Fact]
    public async Task Une_todolist_se_lie_a_un_module_ouvert_puis_se_delie()
    {
        using var client = factory.CreateClientForUser(
            Interlocked.Increment(ref nextUserId),
            new Dictionary<string, string> { [TodolistModuleCode] = "USER", ["DOFUS"] = "READ_ONLY" });
        var todolist = await CreateTodolist(client, new { name = "Ateliers", moduleCode = "dofus" });
        Assert.Equal("dofus", todolist.ModuleCode);

        using var renamed = await client.PatchAsJsonAsync($"/todolists/{todolist.Id}", new { name = "Mes ateliers" });
        Assert.Equal("dofus", Assert.Single((await client.GetFromJsonAsync<List<TodolistView>>("/todolists"))!).ModuleCode);

        using var unlinked = await client.PatchAsJsonAsync($"/todolists/{todolist.Id}", new { moduleCode = "" });
        Assert.Equal(HttpStatusCode.NoContent, unlinked.StatusCode);
        Assert.Null(Assert.Single((await client.GetFromJsonAsync<List<TodolistView>>("/todolists"))!).ModuleCode);
    }

    [Theory]
    [InlineData("riot")]
    [InlineData("inconnu")]
    [InlineData("todolist")]
    public async Task Un_module_ferme_inconnu_ou_todolist_ne_peut_pas_etre_lie(string moduleCode)
    {
        using var client = NewUser();

        using var response = await client.PostAsJsonAsync("/todolists", new { name = "Ko", moduleCode });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("TODOLIST_MODULE_INVALID", await ReadCode(response));
    }

    [Fact]
    public async Task La_modification_reverifie_les_invariants_sur_l_etat_obtenu()
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Fav", favorite = true });

        using var response = await client.PatchAsJsonAsync($"/todolists/{todolist.Id}", new { active = false });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INACTIVE_TODOLIST_CANNOT_BE_FAVORITE", await ReadCode(response));
    }

    [Fact]
    public async Task La_todolist_d_un_autre_est_introuvable()
    {
        using var owner = NewUser();
        using var stranger = NewUser();
        var todolist = await CreateTodolist(owner, new { name = "Privée" });

        using var read = await stranger.GetAsync($"/todolists/{todolist.Id}/todos");
        using var update = await stranger.PatchAsJsonAsync($"/todolists/{todolist.Id}", new { name = "Volée" });
        using var delete = await stranger.DeleteAsync($"/todolists/{todolist.Id}");
        using var addTodo = await stranger.PostAsJsonAsync($"/todolists/{todolist.Id}/todos", new { name = "Intrus" });

        foreach (var response in new[] { read, update, delete, addTodo })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("TODOLIST_NOT_FOUND", await ReadCode(response));
        }
        Assert.Empty((await stranger.GetFromJsonAsync<List<TodolistView>>("/todolists"))!);
        Assert.Equal("Privée", Assert.Single((await owner.GetFromJsonAsync<List<TodolistView>>("/todolists"))!).Name);
    }

    [Fact]
    public async Task Supprimer_une_todolist_emporte_ses_todos()
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Jetable" });
        await CreateTodo(client, todolist.Id, new { name = "Tâche" });

        using var response = await client.DeleteAsync($"/todolists/{todolist.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<TodolistView>>("/todolists"))!);
        using var todos = await client.GetAsync($"/todolists/{todolist.Id}/todos");
        Assert.Equal(HttpStatusCode.NotFound, todos.StatusCode);
    }

    [Fact]
    public async Task Un_todo_nait_non_termine_et_sa_priorite_circule_en_texte()
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Liste" });

        // `completed` est ignoré à la création.
        await CreateTodo(client, todolist.Id, new { name = "Pain", description = "complet", completed = true, priority = "urgent" });

        var json = await client.GetFromJsonAsync<JsonElement>($"/todolists/{todolist.Id}/todos");
        var todo = Assert.Single(json.EnumerateArray());
        Assert.Equal("Pain", todo.GetProperty("name").GetString());
        Assert.Equal("complet", todo.GetProperty("description").GetString());
        Assert.False(todo.GetProperty("completed").GetBoolean());
        Assert.Equal("URGENT", todo.GetProperty("priority").GetString());
        Assert.Equal(todolist.Id, todo.GetProperty("todolistId").GetInt64());
        Assert.Equal(0, todo.GetProperty("displayOrder").GetInt64());
    }

    [Theory]
    [InlineData("""{"description":"sans nom"}""", "TODO_NAME_REQUIRED")]
    [InlineData("""{"name":"Ko","priority":"BASSE"}""", "TODO_PRIORITY_INVALID")]
    public async Task Un_todo_invalide_est_refuse_avec_son_code(string body, string code)
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Liste" });

        using var response = await client.PostAsync(
            $"/todolists/{todolist.Id}/todos", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await ReadCode(response));
    }

    [Fact]
    public async Task Cocher_un_todo_ne_touche_pas_au_reste()
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Liste" });
        var todo = await CreateTodo(client, todolist.Id, new { name = "Pain", priority = "HAUT", displayOrder = 2 });

        using var response = await client.PatchAsJsonAsync($"/todolists/{todolist.Id}/todos/{todo.Id}", new { completed = true });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = Assert.Single((await client.GetFromJsonAsync<List<TodoView>>($"/todolists/{todolist.Id}/todos"))!);
        Assert.Equal(todo with { Completed = true }, updated);
    }

    [Fact]
    public async Task Un_todo_designe_par_une_autre_todolist_est_introuvable()
    {
        using var client = NewUser();
        var first = await CreateTodolist(client, new { name = "Première" });
        var second = await CreateTodolist(client, new { name = "Seconde" });
        var todo = await CreateTodo(client, first.Id, new { name = "Rangé dans la première" });

        using var update = await client.PatchAsJsonAsync($"/todolists/{second.Id}/todos/{todo.Id}", new { name = "Déplacé" });
        using var delete = await client.DeleteAsync($"/todolists/{second.Id}/todos/{todo.Id}");

        foreach (var response in new[] { update, delete })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("TODO_NOT_FOUND", await ReadCode(response));
        }
        Assert.Equal("Rangé dans la première",
            Assert.Single((await client.GetFromJsonAsync<List<TodoView>>($"/todolists/{first.Id}/todos"))!).Name);
    }

    [Fact]
    public async Task Le_todo_d_un_autre_ne_peut_etre_ni_modifie_ni_supprime()
    {
        using var owner = NewUser();
        using var stranger = NewUser();
        var todolist = await CreateTodolist(owner, new { name = "Privée" });
        var todo = await CreateTodo(owner, todolist.Id, new { name = "Secret" });

        using var update = await stranger.PatchAsJsonAsync($"/todolists/{todolist.Id}/todos/{todo.Id}", new { completed = true });
        using var delete = await stranger.DeleteAsync($"/todolists/{todolist.Id}/todos/{todo.Id}");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.False(Assert.Single((await owner.GetFromJsonAsync<List<TodoView>>($"/todolists/{todolist.Id}/todos"))!).Completed);
    }

    [Fact]
    public async Task Supprimer_un_todo_le_retire_de_sa_liste()
    {
        using var client = NewUser();
        var todolist = await CreateTodolist(client, new { name = "Liste" });
        var todo = await CreateTodo(client, todolist.Id, new { name = "Pain" });

        using var response = await client.DeleteAsync($"/todolists/{todolist.Id}/todos/{todo.Id}");
        using var again = await client.DeleteAsync($"/todolists/{todolist.Id}/todos/{todo.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<TodoView>>($"/todolists/{todolist.Id}/todos"))!);
    }
}
