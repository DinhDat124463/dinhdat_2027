$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$env:TEMP = "$PSScriptRoot\temp"
$env:TMP = $env:TEMP
Set-Location "$PSScriptRoot\ODA\bin"
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach ($name in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_sanhop_core') {
    [void][Reflection.Assembly]::LoadFrom((Resolve-Path "$name.dll"))
}
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path 'kcs_sanhop_app.exe'))
[Windows.Application]::ResourceAssembly = $assembly
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
public class UnsavedDrawing : RealProxy {
    public List<string> Calls = new List<string>();
    public UnsavedDrawing(Type contract) : base(contract) {}
    public void Attach(object owner, System.Reflection.FieldInfo field) { field.SetValue(owner,GetTransparentProxy()); }
    public override IMessage Invoke(IMessage message) {
        IMethodCallMessage call = (IMethodCallMessage)message;
        Calls.Add(call.MethodName);
        object result = call.MethodName == "get_HasUnsavedChanges" ? (object)true : null;
        return new ReturnMessage(result,null,0,call.LogicalCallContext,call);
    }
}
"@
$app = [Activator]::CreateInstance($assembly.GetType('kcs_sanhop_app.Application',$true))
$app.InitializeComponent()
if ($app.ShutdownMode -ne 'OnMainWindowClose') { throw 'Wrong compiled shutdown mode' }
[Windows.Application].GetField('_startupUri',[Reflection.BindingFlags]'Instance,NonPublic').SetValue($app,$null)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$mainType = $assembly.GetType('kcs_sanhop_app.MainWindow',$true)
$ctor = $mainType.GetConstructor($flags,$null,[Type[]]@([string],[bool]),$null)
$main = $ctor.Invoke(@("$PSScriptRoot\layers.json",$false))
if ($app.MainWindow -ne $main) {throw 'Unexpected startup window'}
$main.WindowState = 'Normal'
$main.Width = [double]::NaN
$closeMethod = $mainType.GetMethod('MainWindow_Confirm_Drawing_Closing',$flags)
$main.Add_Closing([Delegate]::CreateDelegate([ComponentModel.CancelEventHandler],$main,$closeMethod))
$apiField = $mainType.GetField('cadApi',$flags)
$drawing = [UnsavedDrawing]::new($apiField.FieldType)
$drawing.Attach($main,$apiField)
$script:closed = $false
$script:exited = $false
$main.Add_Closed({ $script:closed = $true })
$app.Add_Exit({ $script:exited = $true })
function Select-DialogButton([string]$buttonName) {
    $callback = [Action]{
        $dialog = @($app.Windows | Where-Object { $_.GetType().Name -eq 'vMessageBox' })[0]
        if ($null -eq $dialog) { throw 'Save prompt missing' }
        $dialog.Opacity = 0
        $dialog.ShowInTaskbar = $false
        $button = $dialog.FindName($buttonName)
        $button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    }.GetNewClosure()
    [void]$app.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Loaded,$callback)
}
[void]$app.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::ApplicationIdle,[Action]{
    try {
        foreach ($tab in 'rdbBottomSlabSteel','rdbTopSlabSteel','rdbTopAdditionalSteel') {
            $main.FindName($tab).IsChecked = $true
        }
        $editors = @($app.Windows | Where-Object { $_.GetType().Name -eq 'vBottomRebar' })
        if ($editors.Count -ne 3) { throw "Expected three editors, found $($editors.Count)" }
        "PASS opened three steel tabs; registered windows $($app.Windows.Count)" | Write-Output | Out-Host
        Select-DialogButton 'butCancel'
        $main.Close()
        if ($script:closed -or $app.Windows.Count -ne 4 -or $main.Dispatcher.HasShutdownStarted) {throw 'Cancel failed'}
        'PASS Cancel kept main window and editors' | Out-Host
        Select-DialogButton 'butNo'
        $main.Close()
        if (!$script:closed -or !$drawing.Calls.Contains('Dispose')) { throw 'Confirmed close failed' }
    } catch {
        $script:testError = $_.ToString()
        $app.Shutdown(1)
    }
})
$result = $app.Run()
if ($script:testError) { throw $script:testError }
if ($result -ne 0 -or !$script:closed -or !$script:exited -or $app.Windows.Count -ne 0) { throw 'Application failed to exit cleanly' }
'PASS confirmed close fired Closed and Exit, disposed CAD and released all windows'
