using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace DynamicIslandMedia.Helpers
{
    public sealed class SpringEase : EasingFunctionBase
    {
        public static readonly DependencyProperty DampingRatioProperty = DependencyProperty.Register(
            nameof(DampingRatio),
            typeof(double),
            typeof(SpringEase),
            new PropertyMetadata(1.0));

        public static readonly DependencyProperty AngularFrequencyProperty = DependencyProperty.Register(
            nameof(AngularFrequency),
            typeof(double),
            typeof(SpringEase),
            new PropertyMetadata(7.4));

        public SpringEase()
        {
            EasingMode = EasingMode.EaseIn;
        }

        public SpringEase(double dampingRatio, double angularFrequency)
        {
            DampingRatio = dampingRatio;
            AngularFrequency = angularFrequency;
            EasingMode = EasingMode.EaseIn;
        }

        public double DampingRatio
        {
            get => (double)GetValue(DampingRatioProperty);
            set => SetValue(DampingRatioProperty, value);
        }

        public double AngularFrequency
        {
            get => (double)GetValue(AngularFrequencyProperty);
            set => SetValue(AngularFrequencyProperty, value);
        }

        public static SpringEase CreateExpand()
            => new(dampingRatio: 1.0, angularFrequency: 7.4);

        public static SpringEase CreateCollapse()
            => new(dampingRatio: 1.0, angularFrequency: 6.5);

        public static double Evaluate(double normalizedTime, double dampingRatio, double angularFrequency)
        {
            if (normalizedTime <= 0.0) return 0.0;
            if (normalizedTime >= 1.0) return 1.0;

            double z = Math.Max(0.0, dampingRatio);
            double w = Math.Max(0.01, angularFrequency);

            double endValue = EvaluateRaw(1.0, z, w);
            if (Math.Abs(endValue) < 1e-6)
            {
                return normalizedTime;
            }

            return EvaluateRaw(normalizedTime, z, w) / endValue;
        }

        protected override Freezable CreateInstanceCore() => new SpringEase();

        protected override double EaseInCore(double normalizedTime)
            => Evaluate(normalizedTime, DampingRatio, AngularFrequency);

        private static double EvaluateRaw(double t, double z, double w)
        {
            if (z < 1.0)
            {
                double sqrtOneMinusZ2 = Math.Sqrt(Math.Max(1e-8, 1.0 - (z * z)));
                double wd = w * sqrtOneMinusZ2;
                double decay = Math.Exp(-z * w * t);
                return 1.0 - (decay * (Math.Cos(wd * t) + ((z / sqrtOneMinusZ2) * Math.Sin(wd * t))));
            }

            double criticalDecay = Math.Exp(-w * t);
            return 1.0 - (criticalDecay * (1.0 + (w * t)));
        }
    }
}
