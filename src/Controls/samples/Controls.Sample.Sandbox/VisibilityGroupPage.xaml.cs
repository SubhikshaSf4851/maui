namespace Maui.Controls.Sample;

public partial class VisibilityGroupPage : ContentPage
{
	public VisibilityGroupPage()
	{
		InitializeComponent();
	}

	void OnToggleReviewClicked(object? sender, EventArgs e)
	{
		ReviewItem.IsVisible = !ReviewItem.IsVisible;
		StatusLabel.Text = ReviewItem.IsVisible
			? "Visible: Edit | Review | Share | Delete"
			: "Hidden: Edit | Share | Delete";
	}
}
