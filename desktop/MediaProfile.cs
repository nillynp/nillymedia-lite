using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Interop;
using System.Collections.Generic;
using NillyShellAI;
using NillyHub;

namespace NillyMediaLite
{
    internal sealed partial class MainWindow
    {
        private readonly FileStream _lease;
        private readonly string _owner="";
        private bool _unreadable;
        internal bool ReloadProfile { get; private set; }

        private bool Member {
            get {
                if(_owner=="" || _lease==null || !AccountScope.CanPersist || _owner!=AccountScope.Key) return false;
                string current;
                return HubIdentity.Load(out current)!="" && current==_owner;
            }
        }
        private string ThemePath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyHub","profiles",_owner,"suite.theme"); }
        }
        private void ChangeTheme() {
            SetPalette(!_dark);
            if(!Member) return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
                WriteAtomic(ThemePath,Encoding.ASCII.GetBytes(_dark ? "dark" : "light"));
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        private static void WriteAtomic(string file, byte[] data) {
            string tmp=Path.Combine(Path.GetDirectoryName(file),Guid.NewGuid().ToString("N")+".tmp");
            try {
                File.WriteAllBytes(tmp,data);
                if(File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally { if(File.Exists(tmp))File.Delete(tmp); }
        }
        private byte[] Entropy(string path) {
            return Encoding.UTF8.GetBytes("NillyMediaLite|"+_owner+"|"+Path.GetFileName(path));
        }
        private void WritePrivate(string path,byte[] plain) {
            try {
                if(!Member)throw new UnauthorizedAccessException();
                WriteAtomic(path, ProtectedData.Protect(plain,Entropy(path),DataProtectionScope.CurrentUser));
            } finally { Array.Clear(plain,0,plain.Length); }
        }
        private byte[] ReadPrivate(string path) {
            if(!Member)throw new UnauthorizedAccessException();
            return ProtectedData.Unprotect(File.ReadAllBytes(path),Entropy(path),DataProtectionScope.CurrentUser);
        }
        private string SettingsPath {
            get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyMediaLite","profiles",_owner,"settings.bin");}
        }
        // Save playback preferences only. No playback history, paths or recordings here.
        private bool SaveSettings() {
            if(!Member || _unreadable) return false;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                WritePrivate(SettingsPath,new byte[]{1,(byte)Math.Round(_volSlider.Value*100),(byte)_speedIdx,
                    (byte)((_isLoop?1:0)|(_media.IsMuted?2:0)|(_playlistPane.Visibility==Visibility.Visible?4:0))});
                return true;
            } catch(IOException){} catch(UnauthorizedAccessException){} catch(CryptographicException){}
            return false;
        }
        private void LoadSettings() {
            if(!Member)return;
            try {
                if(File.Exists(ThemePath) && File.ReadAllText(ThemePath).Trim()=="light") SetPalette(false);
                if(!File.Exists(SettingsPath))return;
                var v=ReadPrivate(SettingsPath);
                if(v.Length!=4||v[0]!=1||v[1]>100||v[2]>=_speeds.Length||v[3]>7) {
                    _unreadable=true;return;
                }
                _volSlider.Value=v[1]/100.0;
                _speedIdx=v[2];_media.SpeedRatio=_speeds[_speedIdx];_btnSpeed.Content=_speeds[_speedIdx].ToString("0.##")+"×";
                if((v[3]&1)!=0)ToggleLoop();
                if((v[3]&2)!=0)ToggleMute();
                if((v[3]&4)!=0)TogglePlaylist();
            } catch(IOException){_unreadable=true;}catch(UnauthorizedAccessException){_unreadable=true;}catch(CryptographicException){_unreadable=true;}
        }
        private readonly string _guestSession=Guid.NewGuid().ToString("N");
        private string RecordingsDir {
            get {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Sound Recordings","NillyMedia Lite",_owner.Length==0?"Guest-"+_guestSession:_owner);
            }
        }
        private bool CanRecord { get {return _owner=="" || Member;} }
        private sealed class DialogOwner : System.Windows.Forms.IWin32Window {
            public IntPtr Handle {get;private set;}
            public DialogOwner(Window w){ Handle=new WindowInteropHelper(w).Handle; }
        }
        private void ManageAccount() {
            if(_rec.IsRecording){MessageBox.Show(this,"Ολοκλήρωσε πρώτα την ηχογράφηση.","NillyMedia Lite");return;}
            if(Member && !SaveSettings()) {
                MessageBox.Show(this,"Δεν αποθηκεύτηκαν οι ρυθμίσεις.","NillyMedia Lite");
            }
            if(_lease==null) {
                MessageBox.Show(this,"Ο λογαριασμός δεν είναι διαθέσιμος. Άνοιξε ξανά την εφαρμογή αφού κλείσεις το παράθυρο σύνδεσης της σουίτας.","NillyMedia Lite");
                return;
            }
            bool available=false;
            
            try {
                available=AccountScope.Change(_lease,delegate {
                    using(var dialog=new AccountDialog(_dark,1f,HubIdentity.Load(),delegate(string value,string scope){
                        if(value=="")HubIdentity.Forget();else HubIdentity.Remember(value,scope);
                    },HubIdentity.Post)) dialog.ShowDialog(new DialogOwner(this));
                    return true;
                });
            } catch(IOException){} catch(UnauthorizedAccessException){}
            string next;
            HubIdentity.Load(out next);
            if(next!=_owner || (next!="" && !Member) ) {
                ReloadProfile=true;

                Close();
                return;
            }
            
            if(!available) MessageBox.Show(this,"Κλείσε τις άλλες εφαρμογές της σουίτας που χρησιμοποιούν τον λογαριασμό και δοκίμασε ξανά.","NillyMedia Lite");
        }
    }
}