using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Todolists.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Todolists;

public sealed class TodolistDomainTests
{
    private static string CodeOf(Action action) => Assert.ThrowsAny<AppException>(action).Code;

    [Fact]
    public void Une_todolist_creee_sans_options_prend_les_valeurs_par_defaut()
    {
        var todolist = Todolist.Create("Courses", null, null, null, null);

        Assert.Null(todolist.Id);
        Assert.True(todolist.Active);
        Assert.False(todolist.Favorite);
        Assert.Equal("#FFFFFF", todolist.ColorHex);
        Assert.Equal(0, todolist.DisplayOrder);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Une_todolist_sans_nom_est_refusee(string name)
    {
        Assert.Equal("NAME_REQUIRED", CodeOf(() => Todolist.Create(name, null, null, null, null)));
    }

    [Theory]
    [InlineData("#FFF")]
    [InlineData("#3366ff")]
    public void Les_couleurs_courtes_et_longues_sont_acceptees(string color)
    {
        Assert.Equal(color, Todolist.Create("Ok", null, null, color, null).ColorHex);
    }

    [Theory]
    [InlineData("FFFFFF")]
    [InlineData("#FFFF")]
    [InlineData("#GGGGGG")]
    public void Une_couleur_mal_formee_est_refusee(string color)
    {
        Assert.Equal("COLOR_HEX_INVALID", CodeOf(() => Todolist.Create("Ko", null, null, color, null)));
    }

    [Fact]
    public void Une_todolist_inactive_ne_peut_pas_etre_favorite_a_la_creation()
    {
        Assert.Equal(
            "INACTIVE_TODOLIST_CANNOT_BE_FAVORITE",
            CodeOf(() => Todolist.Create("Ko", active: false, favorite: true, null, null)));
    }

    [Fact]
    public void Desactiver_une_favorite_est_refuse_sur_l_etat_obtenu()
    {
        // La règle porte sur deux champs : seul l'état final compte, pas le champ modifié.
        var todolist = Todolist.Create("Fav", active: true, favorite: true, null, null);

        Assert.Equal(
            "INACTIVE_TODOLIST_CANNOT_BE_FAVORITE",
            CodeOf(() => todolist.Update(null, active: false, null, null, null)));
    }

    [Fact]
    public void Une_modification_partielle_ne_touche_que_les_champs_fournis()
    {
        var todolist = Todolist.Rehydrate(7, "Avant", true, false, "#123456", 3, ModuleCode.Dofus);

        todolist.Update("Après", null, null, null, null);

        Assert.Equal("Après", todolist.Name);
        Assert.Equal("#123456", todolist.ColorHex);
        Assert.Equal(3, todolist.DisplayOrder);
        Assert.Equal(ModuleCode.Dofus, todolist.Module);
    }

    [Fact]
    public void Un_todo_nait_non_termine_en_priorite_normale()
    {
        var todo = Todo.Create(1, "Pain", null, null, null);

        Assert.False(todo.Completed);
        Assert.Equal(TodoPriority.NORMAL, todo.Priority);
        Assert.Equal(0, todo.DisplayOrder);
    }

    [Fact]
    public void Un_todo_sans_nom_est_refuse()
    {
        Assert.Equal("TODO_NAME_REQUIRED", CodeOf(() => Todo.Create(1, " ", null, null, null)));
    }

    [Fact]
    public void Vider_le_nom_d_un_todo_est_refuse()
    {
        var todo = Todo.Rehydrate(1, 1, "Pain", null, false, 0, TodoPriority.NORMAL);

        Assert.Equal("TODO_NAME_REQUIRED", CodeOf(() => todo.Update("", null, null, null, null)));
    }

    [Theory]
    [InlineData("URGENT", TodoPriority.URGENT)]
    [InlineData("haut", TodoPriority.HAUT)]
    public void La_priorite_se_lit_sans_tenir_compte_de_la_casse(string value, TodoPriority expected)
    {
        Assert.Equal(expected, TodoPriorities.Parse(value));
    }

    [Theory]
    [InlineData("BASSE")]
    [InlineData("3")]
    [InlineData("")]
    public void Une_priorite_inconnue_est_refusee(string value)
    {
        // "3" est un piège d'Enum.TryParse : il accepte n'importe quel nombre.
        Assert.Equal("TODO_PRIORITY_INVALID", CodeOf(() => TodoPriorities.Parse(value)));
    }
}
