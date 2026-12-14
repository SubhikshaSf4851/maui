using System.Linq;

namespace Maui.Controls.Sample;

public partial class MainPage : ContentPage
{
	ToolbarItem? _dynamicItem;
	ToolbarItem? _primaryItem;

	public MainPage()
	{
		InitializeComponent();
		foreach (var item in ToolbarItems)
			item.Clicked += OnToolbarItemClicked;

		UpdatePreview("Initial XAML groups: edit | share | danger");
	}

	void OnToolbarItemClicked(object? sender, EventArgs e)
	{
		if (sender is ToolbarItem item)
			UpdatePreview($"Tapped {item.Text} (Group={item.Group ?? "null"})");
	}

	void OnApplyGroups(object? sender, EventArgs e)
	{
		EditItem.Group = DuplicateItem.Group = "edit";
		ExportItem.Group = ShareItem.Group = "share";
		DeleteItem.Group = "danger";
		UpdatePreview("Set the five XAML items' Group properties in code");
	}

	void OnClearGroups(object? sender, EventArgs e)
	{
		foreach (var item in ToolbarItems.Where(item => item.Order == ToolbarItemOrder.Secondary))
			item.Group = null;
		UpdatePreview("All secondary groups are null: expect no separators");
	}

	void OnAddItem(object? sender, EventArgs e)
	{
		if (_dynamicItem is not null)
		{
			UpdatePreview("Dynamic item is already present");
			return;
		}

		_dynamicItem = new ToolbarItem
		{
			Text = "Archive (dynamic)",
			Order = ToolbarItemOrder.Secondary,
			Priority = 5,
			Group = "danger"
		};
		_dynamicItem.Clicked += OnToolbarItemClicked;
		ToolbarItems.Add(_dynamicItem);
		UpdatePreview("Added Archive (dynamic) to danger at Priority 5");
	}

	void OnRemoveItem(object? sender, EventArgs e)
	{
		if (_dynamicItem is null)
		{
			UpdatePreview("No dynamic item to remove");
			return;
		}

		ToolbarItems.Remove(_dynamicItem);
		_dynamicItem.Clicked -= OnToolbarItemClicked;
		_dynamicItem = null;
		UpdatePreview("Removed Archive (dynamic)");
	}

	void OnChangeGroup(object? sender, EventArgs e)
	{
		if (_dynamicItem is null)
		{
			UpdatePreview("Add the dynamic item first");
			return;
		}

		_dynamicItem.Group = _dynamicItem.Group switch
		{
			"danger" => "edit",
			"edit" => null,
			_ => "danger"
		};
		UpdatePreview($"Changed dynamic Group to {_dynamicItem.Group ?? "null"}");
	}

	void OnMoveItem(object? sender, EventArgs e)
	{
		if (_dynamicItem is null)
		{
			UpdatePreview("Add the dynamic item first");
			return;
		}

		_dynamicItem.Priority = _dynamicItem.Priority == 5 ? -2 : 5;
		UpdatePreview($"Changed dynamic Priority to {_dynamicItem.Priority}");
	}

	void OnModifyItem(object? sender, EventArgs e)
	{
		if (_dynamicItem is null)
		{
			UpdatePreview("Add the dynamic item first");
			return;
		}

		_dynamicItem.IsVisible = !_dynamicItem.IsVisible;
		_dynamicItem.Text = _dynamicItem.IsVisible ? "Archive (dynamic)" : "Hidden archive";
		UpdatePreview($"Dynamic item is {(_dynamicItem.IsVisible ? "visible" : "hidden")}; Text changed");
	}

	void OnMoveShare(object? sender, EventArgs e)
	{
		ShareItem.Priority = ShareItem.Priority == 3 ? -1 : 3;
		UpdatePreview($"Share Priority changed to {ShareItem.Priority}");
	}

	void OnTogglePrimary(object? sender, EventArgs e)
	{
		if (_primaryItem is null)
		{
			_primaryItem = new ToolbarItem { Text = "Primary", Order = ToolbarItemOrder.Primary, Group = "share" };
			_primaryItem.Clicked += OnToolbarItemClicked;
			ToolbarItems.Add(_primaryItem);
			UpdatePreview("Added Primary with Group=share; overflow unchanged");
		}
		else
		{
			ToolbarItems.Remove(_primaryItem);
			_primaryItem.Clicked -= OnToolbarItemClicked;
			_primaryItem = null;
			UpdatePreview("Removed Primary; overflow unchanged");
		}
	}

	void OnResetGroups(object? sender, EventArgs e)
	{
		if (_dynamicItem is not null)
		{
			ToolbarItems.Remove(_dynamicItem);
			_dynamicItem.Clicked -= OnToolbarItemClicked;
			_dynamicItem = null;
		}

		if (_primaryItem is not null)
		{
			ToolbarItems.Remove(_primaryItem);
			_primaryItem.Clicked -= OnToolbarItemClicked;
			_primaryItem = null;
		}

		EditItem.Group = DuplicateItem.Group = "edit";
		ExportItem.Group = ShareItem.Group = "share";
		DeleteItem.Group = "danger";
		ShareItem.Priority = 3;
		UpdatePreview("Restored initial XAML example");
	}

	void UpdatePreview(string action)
	{
		var items = ToolbarItems
			.Where(item => item.Order == ToolbarItemOrder.Secondary && item.IsVisible)
			.OrderBy(item => item.Priority)
			.ToArray();

		var sections = new List<string>();
		string? previousGroup = null;
		var first = true;
		foreach (var item in items)
		{
			var group = item.Group ?? "null";
			if (first || !string.Equals(previousGroup, item.Group, StringComparison.Ordinal))
				sections.Add($"{item.Text} [{group}]");
			else
				sections[^1] += $", {item.Text} [{group}]";

			previousGroup = item.Group;
			first = false;
		}

		ActionLabel.Text = action;
		PreviewLabel.Text = string.Join(" | ", sections);
		Console.WriteLine($"SANDBOX: {action}; expected overflow: {PreviewLabel.Text}");
	}
}