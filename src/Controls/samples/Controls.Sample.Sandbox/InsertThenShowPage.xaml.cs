namespace Maui.Controls.Sample;

public partial class InsertThenShowPage : ContentPage
{
	readonly ToolbarItem _reviewItem = new()
	{
		Text = "Review",
		Order = ToolbarItemOrder.Secondary,
		Group = "review",
		Priority = 1,
		IsVisible = false
	};

	public InsertThenShowPage()
	{
		InitializeComponent();
	}

	void OnInsertReviewClicked(object? sender, EventArgs e)
	{
		if (ToolbarItems.Contains(_reviewItem))
		{
			StatusLabel.Text = "Review is already inserted.";
			return;
		}

		_reviewItem.IsVisible = false;
		ToolbarItems.Insert(1, _reviewItem);
		StatusLabel.Text = "Inserted while hidden: still Edit | Share | Delete";
	}

	void OnShowReviewClicked(object? sender, EventArgs e)
	{
		if (!ToolbarItems.Contains(_reviewItem))
		{
			StatusLabel.Text = "Insert Review first.";
			return;
		}

		_reviewItem.IsVisible = true;
		StatusLabel.Text = "Visible: Edit | Review | Share | Delete";
	}

	void OnRemoveReviewClicked(object? sender, EventArgs e)
	{
		if (ToolbarItems.Contains(_reviewItem))
		{
			_reviewItem.IsVisible = false;
			ToolbarItems.Remove(_reviewItem);
		}

		StatusLabel.Text = "Initially: Edit | Share | Delete";
	}
}
