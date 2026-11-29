using MahApps.Metro.Converters;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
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
    /// MyPopup.xaml 的交互逻辑
    /// </summary>
    public partial class MyPopup : Popup
    {
        /*需求分析：需要弹出一个信息窗口时，它负责弹出，一定时间后自动淡出。
         * 参数：信息内容  显示时长
         * 需要考虑：
         * 1。是单例还是多例，每个单独需要提示的地方都显示一个全新的有自已独立生命周期的弹窗还是全局就一个单例实例？
         * 2。如果是一个单例，那么多次点击时如何处理？每次都显示最新的方案？
         * 3。涉及到控件属性更改，需要在UI线程上运行。
         * 4。要确定显示的位置
         * 
         * 今天尝试更改一下方案
         * 尝试一下约定总时长
         * 
         */

        //===============可调参数===================
        private static readonly TimeSpan FadeInTime = TimeSpan.FromMilliseconds(1500);
        private static readonly TimeSpan FadeOutTime = TimeSpan.FromMilliseconds(5000);
        private static readonly TimeSpan MinVisibleTime = TimeSpan.FromMilliseconds(1000);
        private const string FallbackInformation = "提示信息...";
        //===============单例状态===================
        private static MyPopup? _instance;
        //===============实例状态===================
        private int _generation;
        private int _pendingToken;
        private DispatcherTimer? _timer;

        //===============依赖属性===================
        public string Message
        {
            get { return (string)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Message.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(nameof(Message), typeof(string), typeof(MyPopup), new PropertyMetadata(string.Empty));


        //===============对外契约===================
        /// <summary>
        /// 对外的显示方法
        /// </summary>
        /// <param name="message">显示内容</param>
        /// <param name="totalVisibleTime">总显示时间，淡入+最小显示时间+淡出</param>
        public static void Show(string message,TimeSpan totalVisibleTime)
        {
            NormalizeParameters(message, totalVisibleTime, out string Text, out TimeSpan timerInterval);//规整参数,使参数一定合规。
            RunOnUiThread(() => ShowCore(Text,timerInterval));
        }

        //===============规整参数===================
        /// <summary>
        /// 保证参数是规整的，有正确的显示信息，有合适的计时器间隔时长
        /// </summary>
        /// <param name="message"></param>
        /// <param name="totalVisibleTime"></param>
        /// <param name="text"></param>
        /// <param name="timerInterval"></param>
        private static void NormalizeParameters(string message, TimeSpan totalVisibleTime, out string text, out TimeSpan timerInterval)
        {
            text = string.IsNullOrWhiteSpace(message) ? FallbackInformation : message.Trim();
            timerInterval = totalVisibleTime > FadeInTime + MinVisibleTime + FadeOutTime ? totalVisibleTime - FadeInTime - FadeOutTime : MinVisibleTime;//计算得到一个最短全显示时长
        }
        //===============UI线程运行===================
        /// <summary>
        /// 确保在UI线程运行
        /// </summary>
        /// <param name="action"></param>
        private static void RunOnUiThread(Action action)
        {
            var app = Application.Current;
            if (app == null) return;

            var dispatcher = app.Dispatcher;
            if (dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished) return;

            if (dispatcher.CheckAccess()) action();
            else
            {
                dispatcher.BeginInvoke(action, DispatcherPriority.Normal);
            }
        }
        //===============创建实例===================
        /// <summary>
        /// 创建显示实例，传递显示信息，显示动作转交给Present实例方法。
        /// </summary>
        /// <param name="text"></param>
        /// <param name="timerInterval"></param>
        /// <returns></returns>
        private static void  ShowCore(string text, TimeSpan timerInterval)
        {
            var popup = _instance ??= new MyPopup();
            popup.Message = text;

            popup.Present(timerInterval);
        }



        //===============编排===================
        private void Present(TimeSpan timerInterval)
        {
            var token = ++_generation;//每次显示前，更新令牌，每一次完整的PRESENT生命周期对应唯一的token值。
                                      //新的PRESENT来了，之前那次的未完成动作就丢弃。
                                      //在本轮完全结束前的每一个耗时操作都需要检测_generation==token，成立才继续执行，不成立就要丢弃。
                                      //用于延迟动作执行时检验是否还是同一轮显示。

            if (Child is not UIElement child) return;

            ResetVisualState();//恢复视觉状态
            DecidePlacement();//确定显示位置
            var wasOpen = IsOpen;//记录新开窗前是否开窗状态，

            if (!wasOpen)
            {
                child.Opacity = 0;
                IsOpen = true;
                Animate(child, 0, 1, FadeInTime);//之间没开窗，这里才淡入。
            }
            else
            {
                IsOpen = true;//之前是开的，直接开新窗。不会闪。
            }

            SheduleHide(timerInterval, token);//安排隐藏

        }

        

        //===============恢复视觉===================
        private void ResetVisualState()
        {
            if (Child is not UIElement child) return;
            child.BeginAnimation(OpacityProperty, null);
            child.Opacity = 1;
        }
        //===============确定位置===================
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

            var active=app.Windows.OfType<Window>().Where(w=>w.IsVisible&&w.IsActive).FirstOrDefault();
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
            HorizontalOffset= 0;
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
            HorizontalOffset = workArea.Left + Math.Max(0, (workArea.Width - size.Width)/2.0);
            VerticalOffset = workArea.Top + Math.Max(0, (workArea.Height - size.Height) / 2.0);
        }
        /// <summary>
        /// 测量得到期待尺寸
        /// </summary>
        /// <returns></returns>
        private Size MeasureContent()
        {
            if (Child is not UIElement child) return Size.Empty;
            Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            return child.DesiredSize;
        }

        //===============动画淡入淡出===================
        private void Animate(UIElement target, double from, double to, TimeSpan fadeTime, Action? action=null)
        {
            _timer?.Stop();//新的动画开始了，先消除掉一切可能对目标属性产生影响的延迟动作
            var animation = new DoubleAnimation(from, to, fadeTime)
            {
                EasingFunction = new QuadraticEase()
                {
                    EasingMode = from < to ? EasingMode.EaseIn : EasingMode.EaseOut
                }
            };
            if (action != null) animation.Completed += (s, e) => action();
           
            target.BeginAnimation(OpacityProperty, animation);
        }
        //===============安排隐藏===================

        private void SheduleHide(TimeSpan timerInterval, int token)
        {
            if (_timer == null)
            {
                _timer = new DispatcherTimer(DispatcherPriority.Normal);
                _timer.Tick += OnHideTick;
            }
            _timer.Stop();
            _timer.Interval = timerInterval;
            _pendingToken = token;//延迟动作开始前记录token，因为token不能传递到下一步的方法中
            _timer.Start();
        }

        private void OnHideTick(object? sender, EventArgs e)
        {
            _timer?.Stop();
            if (_generation != _pendingToken) return;//现在轮次与出发时记录的轮次不符，说明已有新一批的PRESENT，放弃上一轮未完成动作。
            BeginHide();
        }

        private void BeginHide()
        {
            if (Child is not UIElement child) 
            {
                IsOpen = false;
                return;
            }
            var token = _generation;
            Animate(child, 1, 0, FadeOutTime,
                () =>
                {
                    if (_generation != token) return;
                    child.BeginAnimation(OpacityProperty, null);
                    child.Opacity = 1;
                    IsOpen = false;
                }
                );
            {

            }
        }

        //===============可调参数===================

        //===============可调参数===================

        //===============可调参数===================

        //===============可调参数===================



        public MyPopup()
        {
            InitializeComponent();
            DataContext = this;
        }
    }
}
