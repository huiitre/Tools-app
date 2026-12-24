using Microsoft.Extensions.Logging.Abstractions;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Services;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class EliteReferenceSynchronizerTests
{
    private static readonly EliteItem Iron = new("iron", ItemFamily.RawMaterial, "Iron", null, 1, 1, []);
    private static readonly EliteModule Fsd = new(1, "int_hyperdrive_size5_class5", "internal", "FSD", null, null, null, 5, "A", null);

    private static readonly EliteEngineer Farseer = new("Felicity Farseer", 300100, "Deciat", null, null, null, null,
        null, null, null, null, null, null, null, false, false);

    private static EliteRecipe Recipe(params RecipeIngredient[] ingredients) =>
        new(RecipeKind.ShipBlueprint, "Frame Shift Drive", "Increased Range", 1, ["Felicity Farseer"], ingredients, [new("Range", "+10%", true)]);

    [Fact]
    public async Task Un_fichier_vide_arrete_la_synchro_avant_toute_ecriture()
    {
        var transactions = new FakeTransactionManager();
        var synchronizer = Synchronizer(new FakeSource([Iron], [], [Recipe()], [Farseer]), new FakeRepository(), transactions);

        var error = await Assert.ThrowsAsync<AppException>(synchronizer.Run);

        Assert.Equal("ELITE_REFERENCE_FILE_EMPTY", error.Code);
        Assert.Equal(0, transactions.Begun);
    }

    [Fact]
    public async Task Un_ingredient_hors_catalogue_est_ignore_et_signale()
    {
        var repository = new FakeRepository();
        var transactions = new FakeTransactionManager();
        var synchronizer = Synchronizer(
            new FakeSource([Iron], [Fsd], [Recipe(new("iron", 1), new("unknown", 2))], [Farseer]), repository, transactions);

        var report = await synchronizer.Run();

        Assert.Equal([("iron", 1)], repository.Ingredients.Select(row => (row.Ingredient.Symbol, row.Ingredient.Count)));
        Assert.Equal(["unknown (Frame Shift Drive / Increased Range)"], report.SkippedIngredients);
        Assert.Equal(1, report.Effects);
        Assert.Equal(1, report.Engineers.Created);
        Assert.True(transactions.Committed);
    }

    private static EliteReferenceSynchronizer Synchronizer(
        IEliteReferenceSource source, IEliteReferenceRepository repository, ITransactionManager transactions) =>
        new(source, repository, transactions, NullLogger<EliteReferenceSynchronizer>.Instance);

    private sealed class FakeSource(
        List<EliteItem> items, List<EliteModule> modules, List<EliteRecipe> recipes, List<EliteEngineer> engineers) : IEliteReferenceSource
    {
        public Task<List<EliteItem>> FetchItems() => Task.FromResult(items);
        public Task<List<EliteModule>> FetchModules() => Task.FromResult(modules);
        public Task<List<EliteOutfittingEntry>> FetchOutfitting() => Task.FromResult(new List<EliteOutfittingEntry>());
        public Task<List<EliteRecipe>> FetchRecipes() => Task.FromResult(recipes);
        public Task<List<EliteEngineer>> FetchEngineers() => Task.FromResult(engineers);
    }

    private sealed class FakeRepository : IEliteReferenceRepository
    {
        private readonly Dictionary<string, long> engineers = [];
        public List<(long RecipeId, RecipeIngredient Ingredient)> Ingredients { get; } = [];

        public Task<EliteUpsertOutcome> UpsertItem(EliteItem item) => Task.FromResult(EliteUpsertOutcome.Created);
        public Task<int> DeleteItemsExcept(IReadOnlyCollection<string> symbols) => Task.FromResult(0);
        public Task<EliteUpsertOutcome> UpsertModule(EliteModule module) => Task.FromResult(EliteUpsertOutcome.Created);
        public Task<int> DeleteModulesExcept(IReadOnlyCollection<long> fdevIds) => Task.FromResult(0);

        public Task<EliteUpsertOutcome> UpsertOutfitting(EliteOutfittingEntry entry) => Task.FromResult(EliteUpsertOutcome.Created);
        public Task<int> DeleteOutfittingExcept(IReadOnlyCollection<EliteOutfittingEntry> entries) => Task.FromResult(0);

        public Task<EliteUpsertOutcome> UpsertEngineer(EliteEngineer engineer)
        {
            engineers.TryAdd(engineer.Name, engineers.Count + 1);
            return Task.FromResult(EliteUpsertOutcome.Created);
        }

        public Task<Dictionary<string, long>> EnsureEngineers(IReadOnlyCollection<string> names)
        {
            foreach (var name in names)
            {
                engineers.TryAdd(name, engineers.Count + 1);
            }
            return Task.FromResult(new Dictionary<string, long>(engineers));
        }

        public Task<int> DeleteEngineersExcept(IReadOnlyCollection<string> names) => Task.FromResult(0);
        public Task<(long Id, bool Created, bool Updated)> UpsertRecipe(EliteRecipe recipe) => Task.FromResult((1L, true, false));
        public Task<int> DeleteRecipesExcept(IReadOnlyCollection<long> ids) => Task.FromResult(0);

        public Task<int> ReplaceIngredients(IReadOnlyCollection<(long RecipeId, RecipeIngredient Ingredient)> ingredients)
        {
            Ingredients.AddRange(ingredients);
            return Task.FromResult(ingredients.Count);
        }

        public Task<int> ReplaceRecipeEngineers(IReadOnlyCollection<(long RecipeId, long EngineerId)> links) => Task.FromResult(links.Count);
        public Task<int> ReplaceEffects(IReadOnlyCollection<(long RecipeId, int Position, RecipeEffect Effect)> effects) => Task.FromResult(effects.Count);
    }

    private sealed class FakeTransactionManager : ITransactionManager, ITransaction
    {
        public int Begun { get; private set; }
        public bool Committed { get; private set; }

        public Task<ITransaction> BeginAsync()
        {
            Begun++;
            return Task.FromResult<ITransaction>(this);
        }

        public Task CommitAsync()
        {
            Committed = true;
            return Task.CompletedTask;
        }

        public Task RollbackAsync() => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
