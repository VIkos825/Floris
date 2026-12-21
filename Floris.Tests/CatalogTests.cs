using Floris.ViewModels;

namespace Floris.Tests;

/// <summary>Тесты фильтра каталога (<see cref="CatalogFilter"/>) и дерева категорий (<see cref="CategoryNode"/>).</summary>
public class CatalogTests
{
    [Fact(DisplayName = "Фильтр: поисковая строка обрезается по краям и по длине")]
    public void Normalize_TrimsAndLimitsSearch()
    {
        var filter = new CatalogFilter { Search = "  " + new string('р', 80) + "  " };

        filter.Normalize();

        Assert.Equal(CatalogFilter.MaxSearchLength, filter.Search!.Length);
    }

    [Fact(DisplayName = "Фильтр: пустой поиск и пустая категория становятся null")]
    public void Normalize_BlankValuesBecomeNull()
    {
        var filter = new CatalogFilter { Search = "   ", Category = "" };

        filter.Normalize();

        Assert.Null(filter.Search);
        Assert.Null(filter.Category);
    }

    [Theory(DisplayName = "Фильтр: неизвестная сортировка заменяется на сортировку по умолчанию")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("DROP TABLE Products")]
    public void Normalize_UnknownSort_FallsBackToDefault(string? sort)
    {
        var filter = new CatalogFilter { Sort = sort };

        filter.Normalize();

        Assert.Equal(CatalogSort.Popular, filter.Sort);
    }

    [Fact(DisplayName = "Фильтр: допустимая сортировка сохраняется")]
    public void Normalize_KnownSort_IsKept()
    {
        var filter = new CatalogFilter { Sort = CatalogSort.PriceDesc };

        filter.Normalize();

        Assert.Equal(CatalogSort.PriceDesc, filter.Sort);
    }

    private static CategoryNode BuildTree()
    {
        var roses = new CategoryNode { Id = 3, Name = "Розы", Slug = "rozy" };
        var tulips = new CategoryNode { Id = 4, Name = "Тюльпаны", Slug = "tyulpany" };
        var flowers = new CategoryNode { Id = 2, Name = "Цветы поштучно", Slug = "cvety" };
        flowers.Children.Add(roses);
        flowers.Children.Add(tulips);
        return flowers;
    }

    [Fact(DisplayName = "Категории: выбор родителя включает все вложенные категории")]
    public void SelfAndDescendantIds_IncludesChildren()
    {
        var ids = BuildTree().SelfAndDescendantIds().ToList();

        Assert.Equal(new[] { 2, 3, 4 }, ids);
    }

    [Fact(DisplayName = "Категории: у категории без вложенных только её собственный номер")]
    public void SelfAndDescendantIds_Leaf_ReturnsOnlySelf()
    {
        var leaf = new CategoryNode { Id = 7, Name = "Вазы", Slug = "vazy" };

        Assert.Equal(new[] { 7 }, leaf.SelfAndDescendantIds().ToArray());
    }

    [Fact(DisplayName = "Категории: поиск по короткому имени находит вложенную категорию без учёта регистра")]
    public void FindBySlug_FindsNestedNode_IgnoringCase()
    {
        var found = CategoryNode.FindBySlug(new[] { BuildTree() }, "ROZY");

        Assert.NotNull(found);
        Assert.Equal(3, found!.Id);
    }

    [Fact(DisplayName = "Категории: несуществующее короткое имя — null")]
    public void FindBySlug_Unknown_ReturnsNull()
    {
        Assert.Null(CategoryNode.FindBySlug(new[] { BuildTree() }, "no-such-category"));
    }
}
