using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;
using System.Windows.Forms;
using System.Threading;
using System.Globalization;

class FnSetup
{
    const string Name = "HaloDeck - Fn";
    static string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "HaloDeckFn");
    static string exe = Path.Combine(root, "HaloDeckFn.exe");
    static string T(string en, string it) { return UiLanguage.Italian ? it : en; }
    static byte[] Payload()
    {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Bridge"))
        using (var ms = new MemoryStream()) { stream.CopyTo(ms); return ms.ToArray(); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "--check")
            {
                var bytes = Payload();
                return bytes.Length > 1024 && bytes[0] == 'M' && bytes[1] == 'Z' ? 0 : 1;
            }
            if ((args.Length != 1 && args.Length != 2) ||
                (args[0] != "--enable" && args[0] != "--remove")) return 2;
            bool remove = args[0] == "--remove";
            string sid = WindowsIdentity.GetCurrent().User.Value;
            if (args.Length < 2)
            {
                string msg = remove
                    ? T("Remove the Farina Hub Fn helper and its sign-in task?", "Rimuovere il componente Fn e la sua attività di accesso?")
                    : T("Enable physical Fn on this Boot Camp Mac? A helper will run as administrator at sign-in to listen for Apple Fn events. Tested on MacBookPro16,1 only. No driver changes.",
                        "Attivare Fn fisico su questo Mac Boot Camp? Un componente amministrativo ascolterà gli eventi Fn di Apple a ogni accesso. Provato solo su MacBookPro16,1. Nessuna modifica ai driver.");
                if (MessageBox.Show(msg, Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return 2;
                var start = new ProcessStartInfo(Application.ExecutablePath, (remove ? "--remove " : "--enable ") + sid);
                start.UseShellExecute = true;
                start.Verb = "runas";
                start.WorkingDirectory = Environment.SystemDirectory;
                using (var child = Process.Start(start)) { child.WaitForExit(); return child.ExitCode; }
            }
            if (args[1] != sid || !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                throw new Exception(T("Use the same administrator account for Windows and UAC.", "Usa lo stesso account amministratore per Windows e per la conferma UAC."));
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            scheduler.Connect();
            dynamic folder = scheduler.GetFolder(@"\");
            dynamic task = null;
            foreach (dynamic item in folder.GetTasks(1))
                if (String.Equals((string)item.Name, Name, StringComparison.OrdinalIgnoreCase)) task = item;
            if (Directory.Exists(root) && (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                throw new Exception(T("Unexpected installation folder.", "Cartella di installazione imprevista."));
            if (task != null)
            {
                dynamic actions = task.Definition.Actions;
                if (actions.Count != 1 || (int)actions[1].Type != 0 ||
                    !String.Equals((string)actions[1].Path, exe, StringComparison.OrdinalIgnoreCase) ||
                    !String.IsNullOrEmpty((string)actions[1].Arguments))
                    throw new Exception(T("Another task uses this name.", "Un’altra attività usa questo nome."));
                string user = task.Definition.Principal.UserId;
                if (user != sid && ((SecurityIdentifier)new NTAccount(user).Translate(typeof(SecurityIdentifier))).Value != sid)
                    throw new Exception(T("Fn belongs to another account.", "Fn appartiene a un altro account."));
            }
            if (remove)
            {
                if (task == null && File.Exists(exe)) throw new Exception(T("Unmanaged installation.", "Installazione non gestita."));
                if (task != null)
                {
                    bool enabled = task.Enabled;
                    string saved = exe + ".removing";
                    bool moved = false;
                    task.Enabled = false;
                    try
                    {
                        try { using (var stop = EventWaitHandle.OpenExisting(@"Local\HaloDeckAppleFnExitV1")) stop.Set(); }
                        catch (WaitHandleCannotBeOpenedException) {}
                        for (int i=0; i<40 && task.GetInstances(0).Count>0; i++) Thread.Sleep(100);
                        if (task.GetInstances(0).Count>0) throw new Exception(T("Fn is still running. Retry after restarting.", "Fn è ancora in esecuzione. Riprova dopo il riavvio."));
                        if (File.Exists(exe))
                        {
                            File.Move(exe, saved);
                            moved = true;
                        }
                        folder.DeleteTask(Name, 0);
                    }
                    catch
                    {
                        if (moved) File.Move(saved, exe);
                        task.Enabled = enabled;
                        throw;
                    }
                    if (moved) File.Delete(saved);
                    if (Directory.Exists(root) && Directory.GetFileSystemEntries(root).Length == 0) Directory.Delete(root);
                }
            }
            else if (task == null)
            {
                if (!File.Exists(Path.Combine(Environment.SystemDirectory, @"drivers\AppleKeyboardInternalUSB.sys")))
                    throw new Exception(T("AppleKeyboardInternalUSB.sys required.", "È necessario AppleKeyboardInternalUSB.sys."));
                if (Directory.Exists(root)) throw new Exception(T("HaloDeckFn directory already exists.", "La cartella HaloDeckFn esiste già."));
                dynamic def = scheduler.NewTask(0);
                def.RegistrationInfo.Description = "Farina Hub physical Fn support for Apple Boot Camp";
                def.Principal.UserId = sid;
                def.Principal.LogonType = 3;
                def.Principal.RunLevel = 1;
                def.Settings.ExecutionTimeLimit = "PT0S";
                def.Settings.DisallowStartIfOnBatteries = false;
                def.Settings.StopIfGoingOnBatteries = false;
                dynamic trigger = def.Triggers.Create(9);
                trigger.UserId = sid;
                dynamic action = def.Actions.Create(0);
                action.Path = exe;
                action.WorkingDirectory = root;
                Directory.CreateDirectory(root);
                bool registered = false;
                try
                {
                    File.WriteAllBytes(exe, Payload());
                    task = folder.RegisterTaskDefinition(Name, def, 2, sid, null, 3, null);
                    registered = true;
                    task.Run(null);
                    Thread.Sleep(2200);
                    if (task.GetInstances(0).Count == 0) throw new Exception(T("Could not start Fn.", "Impossibile avviare Fn."));
                }
                catch
                {
                    if (registered) folder.DeleteTask(Name, 0);
                    File.Delete(exe);
                    Directory.Delete(root);
                    throw;
                }
            }
            else if (!File.Exists(exe) || task.GetInstances(0).Count == 0)
                throw new Exception(T("Remove the existing Fn component before enabling it again.", "Rimuovi il componente Fn esistente prima di riattivarlo."));
            MessageBox.Show(remove ? T("Fn removed.", "Fn rimosso.") : T("Fn helper active.", "Componente Fn attivo."), Name);
            return 0;
        }
        catch (Exception e) { MessageBox.Show(e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
    }
}
