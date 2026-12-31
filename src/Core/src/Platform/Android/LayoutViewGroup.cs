using System;
using Android.Content;
using Android.Content.Res;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Core.View;
using Microsoft.Maui.Graphics;
using ARect = Android.Graphics.Rect;
using Rectangle = Microsoft.Maui.Graphics.Rect;
using Size = Microsoft.Maui.Graphics.Size;

namespace Microsoft.Maui.Platform
{
	public class LayoutViewGroup : PlatformViewGroup, ICrossPlatformLayoutBacking, IVisualTreeElementProvidable, IHandleWindowInsets
	{
		// When alpha < 1 and HasOverlappingRendering is true, Android renders into an
		// offscreen buffer bounded by the view's own dimensions, clipping overflowing
		// children. Return false only when semi-transparent so Android applies alpha
		// per-child instead, avoiding the implicit clip.
		// When fully opaque (Alpha >= 1), preserve the base class behavior so any
		// future or subclass override is respected rather than hardcoding true.
		public override bool HasOverlappingRendering => Alpha >= 1.0f && base.HasOverlappingRendering;

		readonly ARect _clipRect = new();
		readonly Context _context;
		bool _didSafeAreaEdgeConfigurationChange = true;
		bool _isInsetListenerSet;
		bool _childTouchBlocked;
		bool _dispatchingTouchCancel;
		bool _touchForwardedToParent;
		WeakReference<IOnTouchListener>? _touchListener;

		public bool InputTransparent { get; set; }

		internal Action<MotionEvent>? ChildTouch { get; set; }

		internal bool TouchReceived { get; set; }

		[ThreadStatic]
		static (long DownTime, long EventTime, bool Recognized)? _swipeDispatch;

		internal static bool SwipeRecognized => _swipeDispatch is { Recognized: true };

		internal static void NotifySwipeRecognized(MotionEvent e)
		{
			if (_swipeDispatch is { } dispatch && e.ActionMasked == MotionEventActions.Up &&
				dispatch.DownTime == e.DownTime && dispatch.EventTime == e.EventTime)
			{
				_swipeDispatch = (dispatch.DownTime, dispatch.EventTime, true);
			}
		}

		public LayoutViewGroup(Context context) : base(context)
		{
			_context = context;
		}

		public LayoutViewGroup(IntPtr javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
		{
			var context = Context;
			ArgumentNullException.ThrowIfNull(context);
			_context = context;
		}

		public LayoutViewGroup(Context context, IAttributeSet attrs) : base(context, attrs)
		{
			_context = context;
		}

		public LayoutViewGroup(Context context, IAttributeSet attrs, int defStyleAttr) : base(context, attrs, defStyleAttr)
		{
			_context = context;
		}

		public LayoutViewGroup(Context context, IAttributeSet attrs, int defStyleAttr, int defStyleRes) : base(context, attrs, defStyleAttr, defStyleRes)
		{
			_context = context;
		}

		protected override void OnAttachedToWindow()
		{
			base.OnAttachedToWindow();
			_isInsetListenerSet = MauiWindowInsetListenerExtensions.TrySetMauiWindowInsetListener(this, _context);
		}

		protected override void OnDetachedFromWindow()
		{
			base.OnDetachedFromWindow();
			if (_isInsetListenerSet)
				MauiWindowInsetListenerExtensions.RemoveMauiWindowInsetListener(this, _context);

			_didSafeAreaEdgeConfigurationChange = true;
			_isInsetListenerSet = false;
		}

		public bool ClipsToBounds { get; set; }

		public ICrossPlatformLayout? CrossPlatformLayout
		{
			get; set;
		}

		Graphics.Size CrossPlatformMeasure(double widthConstraint, double heightConstraint)
		{
			return CrossPlatformLayout?.CrossPlatformMeasure(widthConstraint, heightConstraint) ?? Graphics.Size.Zero;
		}

		Graphics.Size CrossPlatformArrange(Graphics.Rect bounds)
		{
			return CrossPlatformLayout?.CrossPlatformArrange(bounds) ?? Graphics.Size.Zero;
		}

		// TODO: Possibly reconcile this code with ViewHandlerExtensions.MeasureVirtualView
		// If you make changes here please review if those changes should also
		// apply to ViewHandlerExtensions.MeasureVirtualView
		protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
		{
			if (CrossPlatformMeasure == null)
			{
				base.OnMeasure(widthMeasureSpec, heightMeasureSpec);
				return;
			}

			var deviceIndependentWidth = widthMeasureSpec.ToDouble(_context);
			var deviceIndependentHeight = heightMeasureSpec.ToDouble(_context);

			// Account for padding in available space
			var paddingLeft = _context.FromPixels(PaddingLeft);
			var paddingTop = _context.FromPixels(PaddingTop);
			var paddingRight = _context.FromPixels(PaddingRight);
			var paddingBottom = _context.FromPixels(PaddingBottom);

			var availableWidth = Math.Max(0, deviceIndependentWidth - paddingLeft - paddingRight);
			var availableHeight = Math.Max(0, deviceIndependentHeight - paddingTop - paddingBottom);

			var widthMode = MeasureSpec.GetMode(widthMeasureSpec);
			var heightMode = MeasureSpec.GetMode(heightMeasureSpec);
			var measure = CrossPlatformMeasure(availableWidth, availableHeight);

			// If the measure spec was exact, we should return the explicit size value, even if the content
			// measure came out to a different size
			var width = widthMode == MeasureSpecMode.Exactly ? deviceIndependentWidth : measure.Width + paddingLeft + paddingRight;
			var height = heightMode == MeasureSpecMode.Exactly ? deviceIndependentHeight : measure.Height + paddingTop + paddingBottom;

			var platformWidth = _context.ToPixels(width);
			var platformHeight = _context.ToPixels(height);

			// Minimum values win over everything
			platformWidth = Math.Max(MinimumWidth, platformWidth);
			platformHeight = Math.Max(MinimumHeight, platformHeight);

			SetMeasuredDimension((int)platformWidth, (int)platformHeight);
		}

		// TODO: Possibly reconcile this code with ViewHandlerExtensions.MeasureVirtualView
		// If you make changes here please review if those changes should also
		// apply to ViewHandlerExtensions.MeasureVirtualView
		protected override void OnLayout(bool changed, int l, int t, int r, int b)
		{
			if (CrossPlatformArrange == null || _context == null)
			{
				return;
			}

			var destination = _context.ToCrossPlatformRectInReferenceFrame(l, t, r, b);

			// Account for padding in layout bounds
			var paddingLeft = _context.FromPixels(PaddingLeft);
			var paddingTop = _context.FromPixels(PaddingTop);
			var paddingRight = _context.FromPixels(PaddingRight);
			var paddingBottom = _context.FromPixels(PaddingBottom);

			destination = new Rectangle(
				destination.X + paddingLeft,
				destination.Y + paddingTop,
				Math.Max(0, destination.Width - paddingLeft - paddingRight),
				Math.Max(0, destination.Height - paddingTop - paddingBottom));

			CrossPlatformArrange(destination);

			if (ClipsToBounds)
			{
				_clipRect.Right = r - l;
				_clipRect.Bottom = b - t;
				ClipBounds = _clipRect;
			}
			else
			{
				ClipBounds = null;
			}

			// Overlap-based padding otherwise stays stale after a safe-area view resizes. See #36269.
			if (_isInsetListenerSet &&
				(_didSafeAreaEdgeConfigurationChange ||
					(changed && SafeAreaExtensions.ShouldReapplyInsetsForResize(CrossPlatformLayout, this))))
			{
				ViewCompat.RequestApplyInsets(this);
				_didSafeAreaEdgeConfigurationChange = false;
			}
		}

		protected override void OnConfigurationChanged(Configuration? newConfig)
		{
			base.OnConfigurationChanged(newConfig);

			MauiWindowInsetListener.FindListenerForView(this)?.ResetView(this);
			_didSafeAreaEdgeConfigurationChange = true;
		}

		/// <summary>
		/// Marks that the SafeAreaEdges configuration has changed and window insets must be
		/// reapplied on the next layout pass.
		/// </summary>
		internal void MarkSafeAreaEdgeConfigurationChanged()
		{
			_isInsetListenerSet = MauiWindowInsetListenerExtensions.RefreshMauiWindowInsetListener(this, _context);
			_didSafeAreaEdgeConfigurationChange = true;
			RequestLayout();
		}

		#region IHandleWindowInsets Implementation

		(int left, int top, int right, int bottom) _originalPadding;
		bool _hasStoredOriginalPadding;

		WindowInsetsCompat? IHandleWindowInsets.HandleWindowInsets(View view, WindowInsetsCompat insets)
		{
			if (CrossPlatformLayout is null || insets is null)
			{
				return insets;
			}

			if (!_hasStoredOriginalPadding)
			{
				_originalPadding = (PaddingLeft, PaddingTop, PaddingRight, PaddingBottom);
				_hasStoredOriginalPadding = true;
			}

			return SafeAreaExtensions.ApplyAdjustedSafeAreaInsetsPx(insets, CrossPlatformLayout, _context, view);
		}

		void IHandleWindowInsets.ResetWindowInsets(View view)
		{
			if (_hasStoredOriginalPadding)
			{
				SetPadding(_originalPadding.left, _originalPadding.top, _originalPadding.right, _originalPadding.bottom);
			}
		}

		#endregion

		public override void SetOnTouchListener(IOnTouchListener? listener)
		{
			_touchListener = listener is null ? null : new(listener);
			base.SetOnTouchListener(listener);
		}

		public override bool OnTouchEvent(MotionEvent? e)
		{
			// A forwarded sequence still owes its parent a terminal event after becoming input-transparent.
			var forwardedTerminalEvent = _touchForwardedToParent &&
				(e?.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel);
			if (InputTransparent && !_childTouchBlocked && !forwardedTerminalEvent)
			{
				return false;
			}

			var handled = !InputTransparent && base.OnTouchEvent(e);
			if (!handled && e is not null)
			{
				var parent = Parent;
				while (parent is WrapperView wrapper)
				{
					parent = wrapper.Parent;
				}

				// Only relay a real cancellation, not one Android synthesized while intercepting another event.
				if (parent is LayoutViewGroup layout &&
					(e.ActionMasked != MotionEventActions.Cancel || layout._dispatchingTouchCancel))
				{
					// Stop Android from trying siblings, but let the parent handle the unclaimed touch.
					layout._childTouchBlocked = true;
					if (e.ActionMasked == MotionEventActions.Down)
						_touchForwardedToParent = true;
					return true;
				}
			}

			return handled;
		}

		public override bool DispatchTouchEvent(MotionEvent? e)
		{
			if (e is null || ChildTouch is null)
			{
				return DispatchTouchEventCore(e);
			}

			if (e.ActionMasked != MotionEventActions.Up)
			{
				return DispatchChildTouch(e);
			}

			// Android can copy the event when dispatching to a child, so match by event times.
			var previousDispatch = _swipeDispatch;
			var downTime = e.DownTime;
			var eventTime = e.EventTime;
			var sameDispatch = previousDispatch is { } previous && previous.DownTime == downTime && previous.EventTime == eventTime;
			_swipeDispatch = (downTime, eventTime, false);
			try
			{
				return DispatchChildTouch(e);
			}
			finally
			{
				_swipeDispatch = sameDispatch && SwipeRecognized ? (downTime, eventTime, true) : previousDispatch;
			}
		}

		bool DispatchChildTouch(MotionEvent e)
		{
			TouchReceived = false;
			var handled = DispatchTouchEventCore(e);
			if (!TouchReceived)
			{
				ChildTouch?.Invoke(e);
			}
			return handled;
		}

		bool DispatchTouchEventCore(MotionEvent? e)
		{
			if (e?.ActionMasked == MotionEventActions.Down)
				_touchForwardedToParent = false;

			_childTouchBlocked = false;
			var wasDispatchingCancel = _dispatchingTouchCancel;
			_dispatchingTouchCancel = e?.ActionMasked == MotionEventActions.Cancel;
			bool handled;
			try
			{
				handled = base.DispatchTouchEvent(e);
			}
			finally
			{
				_dispatchingTouchCancel = wasDispatchingCancel;
				if (e?.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel)
					_touchForwardedToParent = false;
			}

			if (!_childTouchBlocked || e is null)
			{
				return handled;
			}

			// A child stopped sibling hit testing, so Android skipped this layout's touch listener.
			if (Enabled && _touchListener?.TryGetTarget(out var listener) == true && listener.OnTouch(this, e))
			{
				return true;
			}

			return OnTouchEvent(e);
		}

		IVisualTreeElement? IVisualTreeElementProvidable.GetElement()
		{
			if (CrossPlatformLayout is IVisualTreeElement layoutElement &&
				layoutElement.IsThisMyPlatformView(this))
			{
				return layoutElement;
			}

			return null;
		}
	}
}
