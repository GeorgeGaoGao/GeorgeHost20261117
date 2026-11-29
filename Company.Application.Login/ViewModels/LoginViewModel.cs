using Company.Applications.Share.Event;
using Company.Applications.Share.Model;
using Company.Core.Dialog;
using Company.Core.IOC;
using Prism.Commands;
using Prism.Mvvm;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Company.Applications.Login.ViewModels
{
    public class LoginViewModel : ReactiveObject
    {
        [Reactive]
        public CurrentUser CurrentUser { get; set; } = new CurrentUser();
        public ICommand LoginCommand { get; set; }
        public ICommand LoginCommand2 { get; set; }
        public LoginViewModel()
        {
            LoginCommand = new DelegateCommand(OnLoginCommand);
            LoginCommand2 = new DelegateCommand(OnLoginCommand2);
        }
          

        private async void OnLoginCommand()
        {
            if (string.IsNullOrEmpty(CurrentUser.Name) || string.IsNullOrEmpty(CurrentUser.Password))
            {
                MyPopup.Show("用户名或密码不能为空",TimeSpan.FromSeconds(2));
                return;
            }
            if (CurrentUser.Name == "Admin" && CurrentUser.Password == "123456")
            {
                PrismProvider.EventAggregator.GetEvent<LoginSuccessEvent>().Publish(CurrentUser);
            }
            else
            {
                //PopupBox.ShowPopup("用户名或密码错误");
                //GeorgePopup.Show("用户名或密码错误", TimeSpan.FromSeconds(2));
                //MyPopup.Show("用户名或密码错误用户名或密码错误用户名或密码错误用户名或密码错误用户名或密码错误用户名或密码错误", TimeSpan.FromSeconds(5));
                //DSPopup.Show("用户名或密码错误", TimeSpan.FromSeconds(2));
                //ToastPopup.Show("用户名或密码错误", TimeSpan.FromSeconds(2));
                //DSPopup.Show("用户名或密码错误",TimeSpan.FromSeconds(2));

                GeorgeBusyIndicator.Begin();
                await Task.Delay(200);
                GeorgeBusyIndicator.End();

               
            }
        }
        private async void OnLoginCommand2()
        {
            if (string.IsNullOrEmpty(CurrentUser.Name) || string.IsNullOrEmpty(CurrentUser.Password))
            {
                MyPopup.Show("用户名或密码不能为空",TimeSpan.FromSeconds(2));
                return;
            }
            if (CurrentUser.Name == "Admin" && CurrentUser.Password == "123456")
            {
                PrismProvider.EventAggregator.GetEvent<LoginSuccessEvent>().Publish(CurrentUser);
            }
            else
            {
                //PopupBox.ShowPopup("用户名或密码错误");
                //GeorgePopup.Show("用户名或密码错误", TimeSpan.FromSeconds(2));
                //MyPopup.Show("这是为了显示信息切换的一个信息", TimeSpan.FromSeconds(5));
                //DSPopup.Show("用户名或密码错误", TimeSpan.FromSeconds(2));
                //ToastPopup.Show("用户名或密码错误", TimeSpan.FromSeconds(2));
                //DSPopup.Show("用户名或密码错误",TimeSpan.FromSeconds(2));

                //BusyIndicator.Begin();
                //await Task.Delay(200);
                //BusyIndicator.Begin();
                //await Task.Delay(2100);

                //BusyIndicator.End();

                GeorgeBusyIndicator.Begin();
                await Task.Delay(350);

                GeorgeBusyIndicator.End();
            }
        }
    }
    
}
