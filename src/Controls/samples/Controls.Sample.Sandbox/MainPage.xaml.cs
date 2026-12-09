namespace Maui.Controls.Sample;

public partial class MainPage : ContentPage
{
	bool _useShell;
	bool _showPrimary;
	bool _showSecondary;
	bool _updatedMetadata;
	bool _navBarVisible = true;
	int _actionClicks;

	public MainPage()
	{
		InitializeComponent();
		BindingContext = this;
	}

	public bool ShowPrimary => _showPrimary;
	public bool ShowSecondary => _showSecondary;

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_useShell = Window?.Page is Shell;
		HostStatus.Text = _useShell ? "Host: Shell" : "Host: NavigationPage";
		SwitchHostButton.Text = _useShell ? "Switch to NavigationPage" : "Switch to Shell";
	}

	void OnSwitchHostClicked(object? sender, EventArgs e)
	{
		if (Window is { } window)
			window.Page = _useShell ? new NavigationPage(new MainPage()) : new SandboxShell();
	}

	void OnPrimaryToggled(object? sender, ToggledEventArgs e)
	{
		_showPrimary = e.Value;
		OnPropertyChanged(nameof(ShowPrimary));
		Console.WriteLine($"SANDBOX: Bound primary visible = {e.Value}");
	}

	void OnSecondaryToggled(object? sender, ToggledEventArgs e)
	{
		_showSecondary = e.Value;
		OnPropertyChanged(nameof(ShowSecondary));
		Console.WriteLine($"SANDBOX: Bound secondary visible = {e.Value}");
	}

	async void OnHideOverflowClicked(object? sender, EventArgs e)
	{
		OverflowButton.IsEnabled = false;
		SecondarySwitch.IsToggled = true;
		await Task.Delay(TimeSpan.FromSeconds(4));
		if (Window is not null)
			SecondarySwitch.IsToggled = false;

		OverflowButton.IsEnabled = true;
	}

	void OnDirectVisibilityClicked(object? sender, EventArgs e)
	{
		DirectAction.IsVisible = !DirectAction.IsVisible;
		DirectVisibilityButton.Text = DirectAction.IsVisible ? "Hide Direct (C#)" : "Show Direct (C#)";
	}

	void OnEnabledClicked(object? sender, EventArgs e)
	{
		var enabled = !PrimaryAction.IsEnabled;
		PrimaryAction.IsEnabled = enabled;
		SecondaryAction.IsEnabled = enabled;
		EnabledButton.Text = enabled ? "Disable Edit and Archive" : "Enable Edit and Archive";
	}

	void OnMetadataClicked(object? sender, EventArgs e)
	{
		_updatedMetadata = !_updatedMetadata;
		PrimaryAction.Text = _updatedMetadata ? "Edit new" : "Edit";
		PrimaryAction.IconImageSource = _updatedMetadata ? ImageSource.FromFile("shopping_cart.png") : null;
		PrimaryAction.BadgeText = _updatedMetadata ? "2" : null;
		SecondaryAction.Text = _updatedMetadata ? "Archive new" : "Archive";
		MetadataButton.Text = _updatedMetadata ? "Restore text and Edit icon/badge" : "Update text and Edit icon/badge";
	}

	void OnNavBarClicked(object? sender, EventArgs e)
	{
		_navBarVisible = !_navBarVisible;
		if (_useShell)
			Shell.SetNavBarIsVisible(this, _navBarVisible);
		else
			NavigationPage.SetHasNavigationBar(this, _navBarVisible);

		NavBarButton.Text = _navBarVisible ? "Hide navigation bar" : "Show navigation bar";
	}

	async void OnPushPageClicked(object? sender, EventArgs e)
	{
		if (sender is not Button button)
			return;

		button.IsEnabled = false;
		try
		{
			var status = new Label { Text = $"Root Edit={ShowPrimary}, Archive={ShowSecondary}" };
			var toggle = new Button { Text = "Toggle both on the previous page", AutomationId = "ToggleInactiveToolbarActions" };
			toggle.Clicked += (_, _) =>
			{
				PrimarySwitch.IsToggled = !ShowPrimary;
				SecondarySwitch.IsToggled = !ShowSecondary;
				status.Text = $"Root Edit={ShowPrimary}, Archive={ShowSecondary}";
			};
			var pop = new Button { Text = "Return to toolbar cases", AutomationId = "ReturnToToolbarCases" };
			pop.Clicked += async (_, _) => await Navigation.PopAsync();
			var otherAction = new ToolbarItem { Text = "Away", AutomationId = "AwayToolbarAction" };
			otherAction.Clicked += (_, _) => status.Text = "Away clicked. Toggle the previous page to continue.";

			await Navigation.PushAsync(new ContentPage
			{
				Title = "Inactive page test",
				ToolbarItems = { otherAction },
				Content = new VerticalStackLayout
				{
					Padding = 24,
					Spacing = 12,
					Children =
					{
						new Label { Text = "Toggle the previous page here. Only Away should remain in this toolbar. Return to check the new primary and overflow state." },
						status,
						toggle,
						pop
					}
				}
			});
		}
		finally
		{
			button.IsEnabled = true;
		}
	}

	void OnToolbarActionClicked(object? sender, EventArgs e)
	{
		if (sender is ToolbarItem item)
		{
			LastAction.Text = $"Last action: {item.Text} ({++_actionClicks} clicks)";
			Console.WriteLine($"SANDBOX: {LastAction.Text}");
		}
	}
}