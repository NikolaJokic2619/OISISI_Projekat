#nullable enable
using System;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace WpfClient;

internal sealed class GridPager
{
    private const int PageSize = 16;
    private readonly DataGrid _grid;
    private readonly Func<IList> _source;
    private readonly Button _previous = new() { Content = "Previous", MinWidth = 80 };
    private readonly Button _next = new() { Content = "Next", MinWidth = 80 };
    private readonly TextBlock _counter = new()
    {
        VerticalAlignment = VerticalAlignment.Center,
        TextAlignment = TextAlignment.Center,
        MinWidth = 76
    };

    private ListCollectionView _view = null!;
    private Predicate<object>? _filter;
    private DataGridColumn? _column;
    private ListSortDirection _direction;
    private int _page = 1;

    public StackPanel Controls { get; } = new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 5, 0, 8)
    };

    public GridPager(DataGrid grid, Func<IList> source)
    {
        _grid = grid;
        _source = source;
        Controls.Children.Add(_previous);
        Controls.Children.Add(_counter);
        Controls.Children.Add(_next);
        _previous.Click += (_, _) => { _page--; ShowPage(); };
        _next.Click += (_, _) => { _page++; ShowPage(); };
        _grid.Sorting += Sort;
        Refresh();
    }

    public void Search(Predicate<object>? filter, object? focus = null)
    {
        _filter = filter;
        _page = 1;
        Refresh(focus);
    }

    private void Sort(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (string.IsNullOrEmpty(e.Column.SortMemberPath))
            return;

        _direction = _column == e.Column && _direction == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;
        _column = e.Column;
        _page = 1;
        Refresh();
    }

    public void Refresh(object? focus = null)
    {
        // Apply the search and sort to the entire list before taking a page.
        var view = new ListCollectionView(_source());
        using (view.DeferRefresh())
        {
            view.Filter = _filter;
            if (_column != null)
            {
                view.SortDescriptions.Add(new SortDescription(_column.SortMemberPath, _direction));
                view.SortDescriptions.Add(new SortDescription("Id", ListSortDirection.Ascending));
            }
        }

        _view = view;
        ShowPage(focus);
    }

    private void ShowPage(object? focus = null)
    {
        int count = _view.Count;
        int pages = (count + PageSize - 1) / PageSize;
        int index = focus == null ? -1 : _view.IndexOf(focus);
        if (index >= 0)
            _page = index / PageSize + 1;

        _page = Math.Clamp(_page, 1, Math.Max(1, pages));
        int start = (_page - 1) * PageSize;
        int length = Math.Min(PageSize, count - start);
        var rows = Enumerable.Range(start, length).Select(_view.GetItemAt).ToList();

        _grid.ItemsSource = rows;
        foreach (var column in _grid.Columns)
            column.SortDirection = column == _column ? _direction : null;

        _previous.IsEnabled = _page > 1;
        _next.IsEnabled = _page < pages;
        _counter.Text = pages == 0 ? "0 / 0" : $"{_page} / {pages}";

        if (index >= 0)
            _grid.SelectedItem = focus;
        if (rows.Count > 0)
            _grid.ScrollIntoView(index >= 0 ? focus : rows[0]);
    }
}
