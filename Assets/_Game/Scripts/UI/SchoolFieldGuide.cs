using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using BullyingGame.Core;
using BullyingGame.Save;

namespace BullyingGame.UI
{
    public class SchoolFieldGuide : MonoBehaviour
    {
        private InputAction journalAction;
        private bool opened;
        private float previousTime;
        private void Awake()
        {
            journalAction=new InputAction("Journal",InputActionType.Button,"<Keyboard>/j");
            journalAction.performed+=_=>OpenJournal("Sekolah");
        }
        private void OnEnable(){journalAction?.Enable();}
        private bool Hold()
        {
            if(opened)return true;
            if(GameStateManager.Instance==null||GameStateManager.Instance.CurrentState!=GameState.Playing||StoryOverlay.Current!=null)return false;
            opened=true;previousTime=Time.timeScale;Time.timeScale=0;GameStateManager.Instance.SetState(GameState.Paused);return true;
        }
        private void Release()
        {
            if(!opened)return;opened=false;Time.timeScale=previousTime;
            if(GameStateManager.Instance!=null&&GameStateManager.Instance.CurrentState==GameState.Paused)GameStateManager.Instance.SetState(GameState.Playing);
        }
        public void OpenJournal(string category)
        {
            if(!Hold())return;
            var b=new StringBuilder("Catatan Aji membedakan pengamatan, keterangan dan hal yang belum diketahui. Kamu boleh meminta bantuan guru meski jurnal belum lengkap.\n\n");
            var entries=SaveManager.Instance?.CurrentData.journalEntries;
            if(entries!=null)foreach(var e in entries.Where(e=>(string.IsNullOrEmpty(e.caseId)?"Sekolah":e.caseId)==category))b.Append("<b>"+e.status+"</b>\n"+e.text+"\n\n");
            if(entries==null||!entries.Any(e=>(string.IsNullOrEmpty(e.caseId)?"Sekolah":e.caseId)==category))b.Append("Belum ada catatan pada bagian ini.");
            StoryOverlay.Show("Jurnal · "+category,b.ToString(),new[]{"Sekolah","Bima","Laras","Raka","Tutup"},i=>
            {
                StoryOverlay.Current?.Dismiss();if(i<4)OpenJournal(new[]{"Sekolah","Bima","Laras","Raka"}[i]);
            },Release);
        }
        private void OnDisable(){journalAction?.Disable();if(opened){StoryOverlay.Current?.Dismiss();Release();}}
        private void OnDestroy(){journalAction?.Dispose();}
    }
}
