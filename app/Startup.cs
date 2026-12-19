using Microsoft.Win32;
using System;
using System.Windows.Forms;

static class Startup {
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string Entry="Wiland Snow";
 static string Command{get{return "\""+Application.ExecutablePath+"\" --startup";}}
 public static bool Enabled{
  get{
   try{using(var key=Registry.CurrentUser.OpenSubKey(Key))
    return key!=null&&string.Equals(key.GetValue(Entry) as string,Command,StringComparison.OrdinalIgnoreCase);
   }catch{return false;}
  }
 }
 public static void Set(bool value){
  try{
   using(var key=Registry.CurrentUser.CreateSubKey(Key)){
    if(value)key.SetValue(Entry,Command,RegistryValueKind.String);
    else if(Enabled)key.DeleteValue(Entry,false);
   }
   if(Enabled!=value)throw new InvalidOperationException();
  }catch{MessageBox.Show("Windows couldn't update startup for this account.","Wiland Snow",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
}
