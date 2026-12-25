using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace VodkaIbra;

public sealed record LocalApp(string Name,string Executable)
{
    public string FileName => Path.GetFileName(Executable);
}
public sealed class LibrarySettings
{
    public bool Arabic {get;set;}
    public List<LocalApp> Apps {get;set;} = new();
}
public sealed class LibraryStore
{
    private readonly string _file;
    public LibraryStore(string folder) { _file=Path.Combine(folder,"library.json"); }
    public LibrarySettings Load()
    {
        if(!File.Exists(_file)) return new(){Arabic=true};
        try { return JsonSerializer.Deserialize<LibrarySettings>(File.ReadAllText(_file)) ?? new(){Arabic=true}; }
        catch (JsonException) { return new(){Arabic=true}; }
        catch (IOException) { return new(){Arabic=true}; }
    }
    public void Save(LibrarySettings state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        var temp=_file+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(temp,_file,true);
    }
    public static bool IsExecutable(string path)=>!string.IsNullOrWhiteSpace(path)&&Path.IsPathFullyQualified(path)&&string.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(path);
}
public partial class MainWindow : Window
{
    private readonly LibraryStore _store;
    private LibrarySettings _state;
    private bool _ready;
    public MainWindow(string? storageOverride=null)
    {
        _store=new LibraryStore(storageOverride??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VODKA IBRA"));
        _state=_store.Load();
        _state.Apps ??= new();
        _state.Apps=_state.Apps.Where(a=>a is not null && !string.IsNullOrWhiteSpace(a.Name)&&!string.IsNullOrWhiteSpace(a.Executable)).DistinctBy(a=>a.Executable,StringComparer.OrdinalIgnoreCase).ToList();
        InitializeComponent();
        _ready=true; ApplyLanguage(); RefreshList();
    }
    private string L(string en,string ar)=>_state.Arabic?ar:en;
    private LocalApp? Selected=>AppList.SelectedItem as LocalApp;
    private void ApplyLanguage()
    {
        ContentGrid.FlowDirection=_state.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        LanguageButton.Content=L("العربية","English");
        HeaderSubtitle.Text=L("YOUR WINDOWS LIBRARY","مكتبة تطبيقاتك على ويندوز");
        LibraryTitle.Text=L("Your library","مكتبتي");
        AddButton.Content=L("+ Add","+ إضافة");
        SearchLabel.Text=L("Search","البحث");
        HeroKicker.Text=L("INDEPENDENT • PRIVATE • LOCAL","مستقل • خاص • محلي");
        HeroTitle.Text=L("Ready to play.","جاهز للتشغيل.");
        DetailsHeading.Text=L("LOCAL APPLICATION","تطبيق محلي");
        DetailText.Text=L("Your library is saved only on this device. No account, downloads or cloud storage.","تُحفظ مكتبتك على هذا الجهاز فقط، بلا حساب أو تنزيلات أو تخزين سحابي.");
        LaunchButton.Content=L("▶  Launch","▶  تشغيل");
        FolderButton.Content=L("Open folder","فتح المجلد");
        RemoveButton.Content=L("Remove","إزالة");
        Credit.Text=L("Designed & developed by Ibrahim Al-Khazraji","تصميم وتطوير إبراهيم الخزرجي");
        UpdateSelection();
    }
    private void ToggleLanguage(object sender,RoutedEventArgs e){_state.Arabic=!_state.Arabic;ApplyLanguage();Save();}
    private void RefreshList(LocalApp? select=null)
    {
        if(!_ready)return;
        var prev=select??Selected; var search=SearchText.Text.Trim();
        AppList.ItemsSource=_state.Apps.Where(a=>a.Name.Contains(search,StringComparison.OrdinalIgnoreCase)||a.FileName.Contains(search,StringComparison.OrdinalIgnoreCase)).OrderBy(a=>a.Name).ToList();
        CountLabel.Text=L($"{_state.Apps.Count} applications",$"{_state.Apps.Count} تطبيق");
        if(prev!=null)AppList.SelectedItem=prev;
        UpdateSelection();
    }
    private void SearchChanged(object sender,TextChangedEventArgs e){if(_ready)RefreshList();}
    private void SelectionChanged(object sender,SelectionChangedEventArgs e){if(_ready)UpdateSelection();}
    private void UpdateSelection()
    {
        if(!_ready)return;
        var a=Selected; bool usable=a!=null&&LibraryStore.IsExecutable(a.Executable);
        SelectedName.Text=a?.Name??L("Select an application","اختر تطبيقاً");
        SelectedPath.Text=a?.Executable??L("Add an installed application to begin.","أضف تطبيقاً مثبتاً على جهازك للبدء.");
        LaunchButton.IsEnabled=usable; FolderButton.IsEnabled=usable; RemoveButton.IsEnabled=a!=null;
        Status.Text=a!=null&&!usable?L("File not found.","الملف غير موجود."):"";
    }
    private void Save()
    {
        try{_store.Save(_state);}
        catch(Exception ex){Status.Text=L("Could not save: ","تعذّر الحفظ: ")+ex.Message;}
    }
    private void AddApp(object sender,RoutedEventArgs e)
    {
        var picker=new OpenFileDialog{Title=L("Choose an installed app","اختر تطبيقاً مثبتاً"),Filter="Windows applications (*.exe)|*.exe",CheckFileExists=true,Multiselect=false};
        if(picker.ShowDialog(this)!=true)return;
        string p=Path.GetFullPath(picker.FileName);
        if(!LibraryStore.IsExecutable(p)){Status.Text=L("Invalid executable.","ملف تشغيل غير صالح.");return;}
        var prior=_state.Apps.FirstOrDefault(a=>string.Equals(a.Executable,p,StringComparison.OrdinalIgnoreCase));
        if(prior!=null){SearchText.Clear();RefreshList(prior);return;}
        var item=new LocalApp(Path.GetFileNameWithoutExtension(p),p);_state.Apps.Add(item);SearchText.Clear();RefreshList(item);Save();
    }
    private void LaunchApp(object sender,RoutedEventArgs e)
    {
        var a=Selected;if(a==null||!LibraryStore.IsExecutable(a.Executable)){UpdateSelection();return;}
        try{Process.Start(new ProcessStartInfo{FileName=a.Executable,WorkingDirectory=Path.GetDirectoryName(a.Executable)!,UseShellExecute=true});Status.Text=L("Sent to Windows.","تم إرسال أمر التشغيل.");}
        catch(Exception ex){Status.Text=L("Launch failed: ","تعذّر التشغيل: ")+ex.Message;}
    }
    private void OpenFolder(object sender,RoutedEventArgs e)
    {
        var a=Selected;if(a==null||!LibraryStore.IsExecutable(a.Executable))return;
        try{Process.Start(new ProcessStartInfo{FileName=Path.GetDirectoryName(a.Executable)!,UseShellExecute=true});}
        catch(Exception ex){Status.Text=ex.Message;}
    }
    private void RemoveApp(object sender,RoutedEventArgs e)
    {
        var a=Selected;if(a==null)return;
        // Remove only the library record; never delete the user's executable or folder.
        _state.Apps.Remove(a);RefreshList();Save();
    }
    private void OpenWebsite(object sender,RoutedEventArgs e)
    {try{Process.Start(new ProcessStartInfo("https://ibraprogram.netlify.app/"){UseShellExecute=true});}catch(Exception ex){Status.Text=ex.Message;}}
    internal void VerifySmoke()
    {
        var executable=Environment.ProcessPath??throw new InvalidOperationException("No executable path.");
        var item=new LocalApp("Local smoke test",executable);
        _state.Apps.Add(item);_state.Arabic=true;ApplyLanguage();RefreshList(item);
        if(Selected!=item||!LaunchButton.IsEnabled||ContentGrid.FlowDirection!=FlowDirection.RightToLeft)throw new InvalidOperationException("Library/Arabic UI.");
        _store.Save(_state);
        var loaded=_store.Load();
        if(!loaded.Arabic||loaded.Apps.Count!=1||loaded.Apps[0]!=item)throw new InvalidOperationException("Persistence.");
        _state.Arabic=false;ApplyLanguage();
        if(ContentGrid.FlowDirection!=FlowDirection.LeftToRight)throw new InvalidOperationException("English UI.");
        SearchText.Text="nothing-match-xyz";if(AppList.Items.Count!=0)throw new InvalidOperationException("Search.");
        SearchText.Clear();RefreshList(item);RemoveApp(this,new RoutedEventArgs());
        if(_store.Load().Apps.Count!=0||!File.Exists(executable))throw new InvalidOperationException("Remove must not delete exe.");
    }
}
