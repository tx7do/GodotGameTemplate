using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 固定行高虚拟列表（精简版）：只为可见行（+缓冲）实例化/复用节点，万级行数据流畅滚动。
/// 用法：
///   list.SetData(itemCount: 10000, rowHeight: 32, createRow: () => new Label(), bind: (row, i) =>
///       ((Label)row).Text = $"第 {i} 行");
/// 行节点需自行设置纵向布局细节；横向上列表会满铺。
/// 注意：这是"固定行高"精简版，满足日志/列表类需求；变高行请改用分页或 Godot 内置容器。
/// </summary>
public sealed partial class VirtualList : ScrollContainer
{
    private Control _content = null!;
    private IReadOnlyList<string> _items = [];
    private Action<Control, int>? _bind;
    private Func<Control>? _createRow;
    private float _rowHeight = 32f;

    /// <summary>当前数据行数。</summary>
    public int ItemCount => _items.Count;

    private readonly List<Control> _liveRows = new();
    private readonly List<Control> _idleRows = new();
    private readonly Dictionary<Control, int> _rowIndex = new();
    private readonly HashSet<int> _liveIndices = new();

    public override void _Ready()
    {
        _content = new Control { Name = "Content" };
        AddChild(_content);
        VerticalScrollMode = ScrollContainer.ScrollMode.ShowAlways;
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
    }

    /// <summary>绑定数据源。items 提供行文本；bind 可做更复杂的行内容定制（会先设置 Text）。</summary>
    public void SetData(IReadOnlyList<string> items, float rowHeight,
        Func<Control>? createRow = null, Action<Control, int>? bind = null)
    {
        _items = items;
        _rowHeight = rowHeight;
        _createRow = createRow ?? DefaultCreateRow;
        _bind = bind;
        ClearRows();
        if (_content == null)
        {
            return;
        }
        _content.CustomMinimumSize = new Vector2(0, items.Count * rowHeight);
        UpdateVisibleRows();
    }

    public void ClearData()
    {
        _items = [];
        ClearRows();
        if (_content != null)
        {
            _content.CustomMinimumSize = Vector2.Zero;
        }
    }

    private static Control DefaultCreateRow()
    {
        var label = new Label { VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontOverride("font", UiBuilder.CjkFont);
        label.AddThemeFontSizeOverride("font_size", 14);
        return label;
    }

    private void ClearRows()
    {
        foreach (var row in _liveRows)
        {
            _rowIndex.Remove(row);
            row.QueueFree();
        }
        _liveRows.Clear();
        _liveIndices.Clear();
        foreach (var row in _idleRows)
        {
            row.QueueFree();
        }
        _idleRows.Clear();
    }

    public override void _Process(double delta)
    {
        UpdateVisibleRows();
    }

    private void UpdateVisibleRows()
    {
        if (_items.Count == 0 || _createRow == null)
        {
            return;
        }

        var viewportHeight = Size.Y > 0 ? Size.Y : 720;
        var scrollY = GetVScrollBar().Value;
        const int BufferRows = 4;
        int first = Math.Max(0, (int)(scrollY / _rowHeight) - BufferRows);
        int last = Math.Min(_items.Count - 1, (int)((scrollY + viewportHeight) / _rowHeight) + BufferRows);

        // 回收范围外的行
        for (var i = _liveRows.Count - 1; i >= 0; i--)
        {
            var row = _liveRows[i];
            var idx = _rowIndex[row];
            if (idx < first || idx > last)
            {
                row.Visible = false;
                _rowIndex.Remove(row);
                _liveIndices.Remove(idx);
                _liveRows.RemoveAt(i);
                _idleRows.Add(row);
            }
        }

        // 填充范围内缺的行
        for (var idx = first; idx <= last; idx++)
        {
            if (_liveIndices.Contains(idx))
            {
                continue;
            }

            var row = TakeRow();
            row.Position = new Vector2(0, idx * _rowHeight);
            row.Size = new Vector2(Size.X, _rowHeight);
            if (row is Label label)
            {
                label.Text = _items[idx];
            }
            _bind?.Invoke(row, idx);
            _rowIndex[row] = idx;
            _liveIndices.Add(idx);
            _liveRows.Add(row);
        }
    }

    private Control TakeRow()
    {
        Control row;
        if (_idleRows.Count > 0)
        {
            row = _idleRows[^1];
            _idleRows.RemoveAt(_idleRows.Count - 1);
            row.Visible = true;
        }
        else
        {
            row = _createRow!();
            _content.AddChild(row);
        }
        return row;
    }
}
