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
    /// GeorgeBusyIndicator.xaml 的交互逻辑
    /// </summary>
    public partial class GeorgeBusyIndicator : Popup
    {
        //===============可调参数======================
        private static readonly TimeSpan ShowDelay = TimeSpan.FromMilliseconds(300);
        private static readonly TimeSpan MinVisible = TimeSpan.FromMilliseconds(800);
        private static readonly TimeSpan FadeInTime = TimeSpan.FromMilliseconds(150);
        private static readonly TimeSpan FadeOutTime = TimeSpan.FromMilliseconds(250);
        private const string FallbackText = "正在处理…";

        //===============单例状态======================
        private static GeorgeBusyIndicator? _instance;

        //===============实例状态======================
        private int _count;                                   // 还没 End 的 Begin 数
        private int _generation;                              // 计数跨越 0 时翻页
        private DispatcherTimer? _timer;                      // 同一时刻只排一个延迟动作
        private readonly Stopwatch _visibleClock = new();     // 单调时钟，算最短显示   这是字段，所以不会每次都new.如果用=>，那就变成了属性，也就是方法，那就会每次都new

        //===============依赖属性======================
        public string Message
        {
            get { return (string)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(nameof(Message), typeof(string), typeof(GeorgeBusyIndicator),
                new PropertyMetadata(FallbackText));

        public GeorgeBusyIndicator()
        {
            InitializeComponent();
            DataContext = this;
        }

        //===============对外契约======================
        public static void Begin(string? message = null)
        {
            RunOnUiThread(() => Instance.BeginCore(message));
        }

        public static void End()
        {
            RunOnUiThread(() => Instance.EndCore());
        }

        private static GeorgeBusyIndicator Instance => _instance ??= new GeorgeBusyIndicator();

        //===============UI线程======================
        private static void RunOnUiThread(Action action)
        {
            var app = Application.Current;
            if (app == null) return;
            var dispatcher = app.Dispatcher;
            if (dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished) return;

            if (dispatcher.CheckAccess()) action();
            else dispatcher.BeginInvoke(action, DispatcherPriority.Normal);
        }

        //===============编排：开始======================

        public void BeginCore2(string? message)
        {
            Message = string.IsNullOrWhiteSpace(message) ? FallbackText : message.Trim();

            if (_count > 0)//前面还有轮次，只计数，不操作。
            {
                _count++;
                return;
            }

            _count = 1;//不为负数，所以这就是为0的情况，可以开始新的一轮了。只有第一个才可能隐藏。
            var token = ++_generation;
            if (IsOpen)
            {
                RestoreVisible(); return;
            }
            StartTimer(ShowDelay, token, () => Open(token));

        }
















        private void BeginCore(string? message)
        {
            Message = string.IsNullOrWhiteSpace(message) ? FallbackText : message.Trim();

            if (_count > 0)//用户计数大于0，说明前面还有用户，那么此次用户只登记计数，不操作。因为不能为负数，所以下面就是等于0的情况了，可以开始一个新用户了。
            {
                _count++;
                return;
            }

            _count = 1;//登记为新鲜用户
            if (IsOpen) //前面没用户了，但是还开着窗，那就说明前一用户已扣除登记，但仍在淡出中，处理方案是取消淡出，全亮显示。前面已更新方案。本次的淡入淡出等都取消了。
            {
                RestoreVisible();
                return;
            }
            var token = ++_generation;//延时操作前，记录令牌。
            StartTimer(ShowDelay, token, () => Open(token));


















            //Message = string.IsNullOrWhiteSpace(message) ? FallbackText : message.Trim();
            //if (_count > 0)
            //{
            //    _count++; return;
            //}
            //_count = 1;
            //var token = _generation;
            //if (IsOpen)
            //{
            //    RestoreVisible(); return;
            //}
            //StartTimer(ShowDelay, token, () => Open(token));
        }

        //===============编排：结束======================
        private void EndCore()
        {

            //每一个BeginCore都要对应一个EndCore，首要的任务是清除用户计数。

            if (_count == 0) return;//已没有登记用户数了，不能再减数，直接撤退。
            if (--_count > 0) return;//清除一个计数后还大于零，那说明还有更多登记用户，只清除一个计数，不做操作。再往下，就是清除一个记数后等于零，也就是最后一个登记用户。可以做淡出并关窗。

            //自己是最后一个登记用户，可以停止自己的计时器，这里也不会停止另外新开启的计时器。所以可以废弃计时器。
            CancelTimer();
            var token = ++_generation; //在后续延时操作开始前记录令牌
            //计算一下自己还有没有剩余时间，有就显示完后淡出，没有就直接淡出

            var remaining = MinVisible - _visibleClock.Elapsed;
            if (remaining < TimeSpan.Zero) BeginHide(token);
            else
            {
                StartTimer(remaining, token, () => BeginHide(token));
            }










            //if (_count == 0) return;
            //if (--_count > 0) return;

            //var token = ++_generation;
            //CancelTimer();
            //if (!IsOpen) return;

            //var remaining = MinVisible - _visibleClock.Elapsed;
            //if (remaining <= TimeSpan.Zero) BeginHide(token);
            //else StartTimer(remaining, token, () => BeginHide(token));
        }


        //===============真正显示======================
        private void Open(int token)
        {
            //计时器到时了，根据拿到的令牌要真正显示
            //这是一个延时动作，要比对出发时的令牌是否有效

            if (token != _generation) return;//当时的令牌已不再有效，什么也不做，撤退。下面就是令牌仍然有效
            if (Child is not UIElement child) return;
            //真正显示，要确定好位置，让不透明度归零。
            DecidePlacement();
            child.BeginAnimation(OpacityProperty, null);
            child.Opacity = 0;//先归零，避免淡入时闪烁
            IsOpen = true;//开窗
            _visibleClock.Restart();//开始计时
            Animate(child, 0, 1, FadeInTime, null);//淡入，无完成后回调。


















            //if (token != _generation) return;
            //if (Child is not UIElement child) return;
            //DecidePlacement();
            //child.BeginAnimation(OpacityProperty, null);
            //child.Opacity = 0;
            //IsOpen = true;
            //_visibleClock.Restart();
            //Animate(child, 0, 1, FadeInTime, null);
        }
        private void RestoreVisible()
        {
            if (Child is not UIElement child) return;
            child.BeginAnimation(OpacityProperty, null);
            child.Opacity = 1;
        }

        private void BeginHide(int token)
        {
            //真正开始淡出。只有当前用户是最后一个用户时才做淡出
            //它来时带着令牌，首先要检查令牌
            //常规防御检查
            //淡出完毕了要关窗

            if (token != _generation) return;
            if (Child is not UIElement child)
            {
                IsOpen = false;//关窗
                return;
            }
            
            Animate(child, 1, 0, FadeOutTime,
                () =>
                {
                    if (token != _generation) return;
                    //丢弃所有动画
                    child.BeginAnimation(OpacityProperty, null);
                    child.Opacity = 0;
                    IsOpen = false;//关窗
                    _visibleClock.Reset();
                }

                );






            //if (token != _generation) return;
            //if (Child is not UIElement child)
            //{
            //    IsOpen = false;
            //    return;
            //}
            //Animate(child, 1, 0, FadeOutTime,
            //    () =>
            //    {
            //        if (token != _generation) return;
            //        child.BeginAnimation(OpacityProperty, null);
            //        child.Opacity = 0;
            //        IsOpen = false;
            //        _visibleClock.Reset();
            //    }
            //    );
        }


        //===============计时器======================
        private void StartTimer(TimeSpan after, int token, Action action)
        {
            //这只是一个计时器，不负责别的事项。
            //每一个计时器，只负责自己这一次的计时处理。

            //每一时都用自己的计时器，先把槽位归零
            CancelTimer();
            var timer = new DispatcherTimer(DispatcherPriority.Normal);
            timer.Interval = after;
            timer.Tick += (s, e) =>
            {
                if (timer != _timer) return;
                _timer = null;
                if (token != _generation) return;
                action();
            };


            _timer = timer;
            timer.Start();
























            //CancelTimer();
            //var timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = after };
            //timer.Tick += (s, e) =>
            //{
            //    timer.Stop();
            //    if (_timer != timer) return;
            //    _timer = null;
            //    if (token != _generation) return;
            //    action();
            //};
            //_timer = timer;
            //timer.Start();
        }

        private void CancelTimer()
        {
            _timer?.Stop();
            _timer = null;
        }
        //===============定位======================
        /// <summary>
        /// 先尝试相对定位，不行就绝对定位
        /// </summary>
        private void DecidePlacement()
        {
            Window? owner = FindOwnerWindow();
            if (owner != null && TryPlaceRelativeToWindow(owner)) return;
            PlaceAbsoluteOnWorkArea();
        }
        /// <summary>
        /// 找一个相对定位的窗口
        /// </summary>
        /// <returns></returns>
        private Window? FindOwnerWindow()
        {
            var app = Application.Current;
            if (app == null) return null;

            var active = app.Windows.OfType<Window>().Where(w => w.IsVisible && w.IsActive).FirstOrDefault();
            if (active != null) return active;

            var main = app.MainWindow;
            if (main != null && main.IsVisible && main.WindowState != WindowState.Minimized) return main;
            else return null;
        }
        /// <summary>
        /// 尝试相对一个窗口确定展示位置
        /// </summary>
        /// <param name="owner"></param>
        /// <returns></returns>
        private bool TryPlaceRelativeToWindow(Window? owner)
        {
            if (owner == null) return false;
            PlacementTarget = owner;
            Placement = PlacementMode.Center;
            HorizontalOffset = 0;
            VerticalOffset = owner.ActualHeight / 3.0;
            return true;
        }
        /// <summary>
        /// 以工作区绝对定位来确定展示位置
        /// </summary>
        private void PlaceAbsoluteOnWorkArea()
        {
            if (Child is not UIElement child) return;
            var workArea = SystemParameters.WorkArea;
            Size size = MeasureContent();
            PlacementTarget = null;
            Placement = PlacementMode.Absolute;
            HorizontalOffset = workArea.Left + Math.Max(0, (workArea.Width - size.Width) / 2.0);
            VerticalOffset = workArea.Top + Math.Max(0, (workArea.Height - size.Height) / 2.0);
        }
        /// <summary>
        /// 测量得到期待尺寸
        /// </summary>
        /// <returns></returns>
        private Size MeasureContent()
        {
            if (Child is not UIElement child) return Size.Empty;
            Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return child.DesiredSize;
        }

        //===============动画======================
        private static void Animate(UIElement target, double from, double to, TimeSpan duration, Action? onCompleted)
        {
            var animation = new DoubleAnimation(from, to, duration)
            {
                EasingFunction = new QuadraticEase
                {
                    EasingMode = from < to ? EasingMode.EaseOut : EasingMode.EaseIn
                }
            };
            if (onCompleted != null) animation.Completed += (s, e) => onCompleted();
            target.BeginAnimation(OpacityProperty, animation);
        }

    }
}
