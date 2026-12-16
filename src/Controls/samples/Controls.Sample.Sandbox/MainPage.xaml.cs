namespace Maui.Controls.Sample;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
		DuplicateItem.SetBinding(ToolbarItem.GroupProperty, static (Entry entry) => entry.Text, source: GroupEntry);
	}

	void OnEditClicked(object? sender, EventArgs e) => GroupEntry.Text = "edit";

	void OnShareClicked(object? sender, EventArgs e) => GroupEntry.Text = "share";

	void OnClearClicked(object? sender, EventArgs e) => GroupEntry.Text = null;
}