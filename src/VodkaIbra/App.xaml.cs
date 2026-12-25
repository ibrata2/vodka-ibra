using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace VodkaIbra;
public partial class App : Application
{
    private void OnStart(object sender, StartupEventArgs e)
    {
        bool smoke = Array.Exists(e.Args, a=>a=="--ui-smoke");
        try
        {
            var root = smoke ? Path.Combine(Path.GetTempPath(),"VodkaIbra-Smoke-"+Guid.NewGuid().ToString("N")) : null;
            var window = new MainWindow(root);
            MainWindow=window;
            window.Show();
            if(smoke)
            {
                Dispatcher.BeginInvoke(new Action(()=>{
                    try { window.VerifySmoke(); Shutdown(0); }
                    catch { Shutdown(1); }
                }), DispatcherPriority.ApplicationIdle);
            }
        }
        catch { Shutdown(1); }
    }
}
