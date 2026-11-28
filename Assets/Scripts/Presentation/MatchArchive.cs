using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hacaton.Core;
using Hacaton.Networking;
using UnityEngine;

namespace Hacaton.Presentation
{
    [Serializable] public sealed class ArchivedMatch
    {
        public string id,utc,black,red,result;
        public double blackScore,redScore;
        public bool finished,network;
        public List<string> frames=new List<string>();
    }
    public sealed class MatchArchive : MonoBehaviour
    {
        public LocalGameController Game;
        public bool Replaying { get; private set; }
        public bool AutoReplay;
        public float ReplayDelay=0.5f;
        private ArchivedMatch recording,replay;
        private GameSession observed;
        private string lastFrame;
        private int index;
        private float next;
        public static string Folder=>Path.Combine(Application.persistentDataPath,"Matches");
        public static List<ArchivedMatch> ReadAll()
        {
            var found=new List<ArchivedMatch>();if(!Directory.Exists(Folder))return found;
            foreach(var file in Directory.GetFiles(Folder,"*.json"))
            {try{var item=JsonUtility.FromJson<ArchivedMatch>(File.ReadAllText(file));if(item!=null&&item.frames!=null&&item.frames.Count>0){MatchProtocol.Decode(Convert.FromBase64String(item.frames[0]));found.Add(item);}}catch(Exception){}}
            return found.OrderByDescending(m=>m.utc).ToList();
        }
        public void Record()
        {
            if(Replaying||Game.Session==null)return;
            if(observed!=Game.Session)
            {
                Save();observed=Game.Session;lastFrame=null;
                recording=new ArchivedMatch{id=Guid.NewGuid().ToString("N"),utc=DateTime.UtcNow.ToString("O"),black="Чёрные",red="Красные",network=Game.IsOnline};
                if(Game.IsOnline){recording.black=Game.Online.Match.BlackName;recording.red=Game.Online.Match.RedName;}
            }
            var snapshot=Game.Session.ExportSnapshot();
            string data=Convert.ToBase64String(MatchProtocol.Encode(new MatchPacket{Kind=PacketKind.State,Color=PointColor.Black,Snapshot=snapshot}));
            if(data==lastFrame)return;lastFrame=data;recording.frames.Add(data);
            recording.blackScore=Game.Session.BlackArea;recording.redScore=Game.Session.RedArea;
            recording.finished=Game.Session.IsFinished;
            recording.result=recording.finished?(Game.Session.Winner==PointColor.None?"Ничья":Game.Session.Winner==PointColor.Black?"Победили чёрные":"Победили красные"):"Не завершена";
            if(recording.finished)Save();
        }
        private void Save()
        {
            if(recording==null||recording.frames.Count==0)return;
            Directory.CreateDirectory(Folder);string target=Path.Combine(Folder,recording.id+".json"),temp=target+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(recording));if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);
        }
        public void Replay(ArchivedMatch item)
        {
            Save();Game.StartLocalGame(MatchProtocol.Decode(Convert.FromBase64String(item.frames[0])).Snapshot.Board.Size);
            Replaying=true;replay=item;index=0;AutoReplay=false;Apply();
        }
        public void NextFrame(){if(replay==null)return;index=Math.Min(index+1,replay.frames.Count-1);Apply();}
        private void Apply()
        {
            Game.Session.ApplySnapshot(MatchProtocol.Decode(Convert.FromBase64String(replay.frames[index])).Snapshot);
            Game.BoardView.Bind(Game.Session);Game.RefreshExtended();Game.BoardView.InputEnabled=false;
        }
        private void Update()
        {
            if(!Game.IsPlaying){if(!Replaying){Save();observed=null;recording=null;}Replaying=false;return;}
            if(!Replaying)return;
            Game.BoardView.InputEnabled=false;
            if(AutoReplay&&Time.unscaledTime>=next){next=Time.unscaledTime+ReplayDelay;NextFrame();}
        }
        private void OnApplicationQuit(){Save();}
        private void OnDestroy(){Save();}
    }
}
