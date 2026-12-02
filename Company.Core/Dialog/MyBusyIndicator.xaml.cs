using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Company.Core.Dialog
{
    /// <summary>
    /// MyBusyIndicator.xaml 的交互逻辑
    /// </summary>
    public partial class MyBusyIndicator : Popup
    {
        //================可调参数====================
        private static readonly TimeSpan ShowDelay = TimeSpan.FromMilliseconds(300); // 显示延迟时间
        private static readonly TimeSpan FadeInTime = TimeSpan.FromMilliseconds(150);// 淡入动画时间
        private static readonly TimeSpan FadeOutTime = TimeSpan.FromMilliseconds(250);// 淡出动画时间
        private static readonly TimeSpan MinVisibleTime = TimeSpan.FromMilliseconds(800); // 最小可见时间   
        private static readonly string FallbackMessage = "正在处理，请稍候..."; // 默认提示信息
        //================单例状态====================
        private static MyBusyIndicator? _instance;
        //================实例状态====================
        private int _count;//用户计数
        private int _generation;//令牌计数

        private DispatcherTimer? _timer;//计时器
        private Stopwatch _visibleClock=new Stopwatch();
        //================依赖属性====================
        public string Message
        {
            get { return (string)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Message.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(nameof(Message), typeof(string), typeof(MyBusyIndicator), new PropertyMetadata(string.Empty));

        //================对外契约====================
        public static void Begin(string? message=null)
        {
            RunOnUiThread(() => Instance.BeginCore(message));
        }
        public static void End()
        {
            RunOnUiThread(() => Instance.EndCore());
        }
        public static MyBusyIndicator Instance => _instance ??= new MyBusyIndicator();

        //================UI线程执行====================
        private static void RunOnUiThread(Action action)
        {
            var app = Application.Current;
            if (app == null) return;

            var dispatcher = app.Dispatcher;
            if (dispatcher.HasShutdownStarted && dispatcher.HasShutdownFinished) return;

            if (dispatcher.CheckAccess()) action();
            else dispatcher.BeginInvoke(action, DispatcherPriority.Normal);
        }
        //================编排-开始====================
        private void BeginCore(string? message)
        {
            Message = string.IsNullOrWhiteSpace(message) ? FallbackMessage : message.Trim();

            if (_count > 0)
            {
                _count++;
                return;
            }
            _count = 1;
            var token = ++_generation;
            if (IsOpen)//有未完成的淡出，全亮显示。
            {
                RestoreVisible();
            }
            StartTimer(ShowDelay, token, () => Open(token));
        }
        //================编排-结束====================
        private void EndCore()//响应用户计数，为延迟操作准备令牌
        {
            if (_count == 0) return;
            if (--_count > 0) return;
            if (Child is not UIElement child) return;
            var token= ++_generation;

            CancelTimer();
            if (!IsOpen) return;
            var remaining = MinVisibleTime - _visibleClock.Elapsed;
            if (remaining <= TimeSpan.Zero) BeginHide(token);
            else StartTimer(remaining, token, () => BeginHide(token));



            //我当时为什么会想到要执行动画，并且在动画完成后再执行BeginHide()呢？

            //Animate(child, 1, 0, FadeOutTime,
            //    () =>
            //    {
            //        CancelTimer();
            //        if (token != _generation) return;

            //        var remaining = MinVisibleTime - _visibleClock.Elapsed;
            //        if (remaining <= TimeSpan.Zero) BeginHide();
            //        else StartTimer(remaining, token, () => BeginHide());
            //    }
            //    );
        }

        private void BeginHide(int token)//只做淡出和关窗。
        {
            //执行前应当检查令牌是否过期，过期则不执行。要带一个TOKEN进来。

            if (token != _generation) return;

            if (Child is not UIElement child) { IsOpen = false; return; }
            Animate(child, 1, 0, FadeOutTime,
                () =>
                {
                    if (token != _generation) return;
                    
                    IsOpen = false;
                    child.BeginAnimation(OpacityProperty, null);
                    child.Opacity = 0;
                    _visibleClock.Reset();
                }
                );
        }



        //================计时器====================
        private void StartTimer(TimeSpan showDelay, int token, Action action)
        {
            CancelTimer();
            var timer=new DispatcherTimer(DispatcherPriority.Normal) { Interval = showDelay};
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                if (timer != _timer) return;//已有新的计时器，废弃未完成的延时动作
                _timer = null;
                if (token != _generation) return;//与出发时相关，令牌已变，废弃未完成的延时动作
                action();
            };
            _timer = timer;
            timer.Start();
        }

        private void CancelTimer()//废弃计时器
        {
            _timer?.Stop();
            _timer = null;
        }

        //================真实显示====================
        private void Open(int token)
        {
            if (Child is not UIElement child) return;
            if (token != _generation) return;

            if (IsOpen)//还有未完成的淡出，全显示，撤退。方案已更新。
            {
                RestoreVisible();
                return;
            }
            //todo
            DecidePlacement();
            _visibleClock.Restart();
            IsOpen = true;
            child.BeginAnimation(OpacityProperty, null);
            child.Opacity = 0;
            Animate(child, 0, 1, FadeInTime, null);
           
        }

        


        private void RestoreVisible()//撤退，恢复全亮显示。作为新鲜用户，但前面有未完成淡出时使用。
        {
            if (Child is not UIElement child) return;
            child.BeginAnimation(OpacityProperty, null);
            child.Opacity = 1;
        }


        private void Animate(UIElement target, double from, double to, TimeSpan timeSpan, Action? action)
        {
            if (target is not UIElement) return;
            var animation = new DoubleAnimation(from, to, timeSpan);
            var token = ++_generation;
            animation.Completed += (s, e) =>
            {
                if (token != _generation) return;
                action?.Invoke();
            };

            target.BeginAnimation(OpacityProperty, animation);

        }

        //================确定位置====================
        private void DecidePlacement()
        {
            Window? owner = FindOwnerWindow();//找到可以相对定位的窗口
            if (owner != null) {PlaceRelativeToWindow(owner);return;}//相对定位
            PlaceAbsoluteToWorkArea();//绝对定位
        }
        private Window? FindOwnerWindow()//找到一个可以相对定位的窗口
        {
            var app = Application.Current;
            if (app == null) return null;

            var active = app.Windows.OfType<Window>().Where(w => w.IsVisible && w.IsActive).FirstOrDefault();
            if (active != null) return active;

            var main = app.MainWindow;
            if (main.IsVisible && main.WindowState != WindowState.Minimized) return main;
            else return null;
        }

        private void PlaceRelativeToWindow(Window owner)//根据窗口相对定位
        {
            if (owner == null) return;
            if (Child is not UIElement child) return;

            PlacementTarget = owner;
            Placement = PlacementMode.Center;
            HorizontalOffset = 0;
            VerticalOffset = owner.ActualHeight / 3.0;
        }
        private void PlaceAbsoluteToWorkArea()//根据工作区域绝对定位
        {
            var workArea = SystemParameters.WorkArea;
            Size size=MeasureContent();

            PlacementTarget = null;
            Placement = PlacementMode.Absolute;
            HorizontalOffset = workArea.Left + Math.Max(0, workArea.Width - size.Width);
            VerticalOffset = workArea.Top + Math.Max(0, workArea.Height - size.Height);
        }

        private Size MeasureContent()//测量期待尺寸
        {
            if (Child is not UIElement child) return Size.Empty;
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return child.DesiredSize;
        }

        //================可调参数====================

        //================可调参数====================

        //================可调参数====================

        //================可调参数====================

        //================可调参数====================

        //================可调参数====================

        //================可调参数====================




        public MyBusyIndicator()
        {
            InitializeComponent();
            DataContext = this;
        }
    }
}
