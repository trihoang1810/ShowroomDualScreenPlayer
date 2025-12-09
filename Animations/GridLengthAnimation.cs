using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace ShowroomDualScreenPlayer.Animations
{
    public class GridLengthAnimation : AnimationTimeline
    {
        public override Type TargetPropertyType => typeof(GridLength);

        public GridLength? From
        {
            get => (GridLength?)GetValue(FromProperty);
            set => SetValue(FromProperty, value);
        }
        public static readonly DependencyProperty FromProperty =
            DependencyProperty.Register(nameof(From), typeof(GridLength?), typeof(GridLengthAnimation));

        public GridLength? To
        {
            get => (GridLength?)GetValue(ToProperty);
            set => SetValue(ToProperty, value);
        }
        public static readonly DependencyProperty ToProperty =
            DependencyProperty.Register(nameof(To), typeof(GridLength?), typeof(GridLengthAnimation));

        public IEasingFunction? EasingFunction
        {
            get => (IEasingFunction?)GetValue(EasingFunctionProperty);
            set => SetValue(EasingFunctionProperty, value);
        }
        public static readonly DependencyProperty EasingFunctionProperty =
            DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(GridLengthAnimation));

        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            var from = From ?? (GridLength)defaultOriginValue;
            var to = To ?? (GridLength)defaultDestinationValue;

            double fromVal = from.Value;
            double toVal = to.Value;
            double progress = animationClock.CurrentProgress ?? 0.0;

            if (EasingFunction != null)
            {
                progress = EasingFunction.Ease(progress);
            }

            double interpolated = fromVal + (toVal - fromVal) * progress;
            return new GridLength(interpolated, GridUnitType.Pixel);
        }

        protected override Freezable CreateInstanceCore() => new GridLengthAnimation();
    }
}
