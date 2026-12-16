namespace Maui.Controls.Sample;

public partial class GroupThenShowPage : ContentPage
{
	public GroupThenShowPage()
	{
		InitializeComponent();
	}

	void OnGroupDraftClicked(object? sender, EventArgs e)
	{
		DraftItem.Group = "draft";
		StatusLabel.Text = DraftItem.IsVisible
			? "Draft is visible in its own group: Edit | Draft | Share"
			: "Grouped while hidden: still Edit | Share";
	}

	void OnShowDraftClicked(object? sender, EventArgs e)
	{
		if (DraftItem.Group != "draft")
		{
			StatusLabel.Text = "Set the Draft group first.";
			return;
		}

		DraftItem.IsVisible = true;
		StatusLabel.Text = "Visible: Edit | Draft | Share";
	}

	void OnResetDraftClicked(object? sender, EventArgs e)
	{
		DraftItem.IsVisible = false;
		DraftItem.Group = null;
		StatusLabel.Text = "Initially: Edit | Share";
	}
}
