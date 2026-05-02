using System.Collections.ObjectModel;
using KompasParser.Models;

namespace KompasParser.UI.ViewModels;

/// <summary>
/// Узел дерева в TreeView. Обёртывает <see cref="OperationDto"/> и добавляет
/// флаги фильтрации/выделения для UI.
/// </summary>
public sealed class OperationNodeViewModel : ViewModelBase
{
    private bool _isExpanded = true;
    private bool _isSelected;
    private bool _isVisibleInTree = true;

    public OperationNodeViewModel(OperationDto dto, OperationNodeViewModel? parent = null)
    {
        Dto = dto;
        Parent = parent;
        Children = new ObservableCollection<OperationNodeViewModel>(
            dto.Children.Select(c => new OperationNodeViewModel(c, this)));
    }

    public OperationDto Dto { get; }
    public OperationNodeViewModel? Parent { get; }
    public ObservableCollection<OperationNodeViewModel> Children { get; }

    public string Name => Dto.Name;
    public string TypeName => Dto.TypeName;
    public OperationKind Kind => Dto.Kind;
    public bool IsSuppressed => Dto.IsSuppressed;
    public bool IsVisible => Dto.IsVisible;

    public string Display => string.IsNullOrEmpty(TypeName) ? Name : $"{Name}  ·  {TypeName}";

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    /// <summary>Видимость в TreeView после применения фильтров.</summary>
    public bool IsVisibleInTree
    {
        get => _isVisibleInTree;
        set => SetProperty(ref _isVisibleInTree, value);
    }

    /// <summary>Иконка-материализация по типу операции.</summary>
    public string IconKey => Kind switch
    {
        OperationKind.Sketch => "PencilRuler",
        OperationKind.Extrude => "ArrowExpandVertical",
        OperationKind.CutExtrude => "ContentCut",
        OperationKind.Revolve => "RotateRight",
        OperationKind.CutRevolve => "RotateLeftVariant",
        OperationKind.Loft => "ChartBellCurve",
        OperationKind.Sweep => "VectorPath",
        OperationKind.Fillet => "Circle",
        OperationKind.Chamfer => "RhombusOutline",
        OperationKind.Hole => "CircleOutline",
        OperationKind.Shell => "Inbox",
        OperationKind.Draft => "TriangleOutline",
        OperationKind.Rib => "Bookshelf",
        OperationKind.Thread => "Spiral",
        OperationKind.Plane => "Texture",
        OperationKind.Axis => "AxisArrow",
        OperationKind.Point => "Circle",
        OperationKind.Mirror => "MirrorRectangle",
        OperationKind.Pattern => "GridLarge",
        OperationKind.Component => "PuzzlePiece",
        OperationKind.Root => "FileTree",
        _ => "Cube",
    };

    /// <summary>
    /// Перечисляет узел и всех его потомков (DFS, включая корень).
    /// </summary>
    public IEnumerable<OperationNodeViewModel> Traverse()
    {
        yield return this;
        foreach (var c in Children)
            foreach (var n in c.Traverse())
                yield return n;
    }
}
