using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal void CaptureDuelPose(Vector2 point, int dir, HeroPose pose, int step, float phase, int wings)
        {
            proxy = true;
            ProxyApply(point, dir, pose == HeroPose.Walk ? HeroFlags.Moving : 0, pose, step, phase, 255);
            transform.position = point;
            view.SetWings(wings);
            Render();
        }
    }

    public partial class DebugCapture
    {
        // Frame, Warrior offset, Mechanic offset. Interpolate the pauses and lunges separately.
        static readonly Vector3[] DuelTrack = {
            new Vector3(0,-49,49), new Vector3(25,-49,49), new Vector3(72,-28,54),
            new Vector3(81,-33,54), new Vector3(94,20,50), new Vector3(122,24,54),
            new Vector3(152,30,60), new Vector3(170,35,65), new Vector3(185,35,87),
            new Vector3(226,-2,66), new Vector3(252,-10,68), new Vector3(271,-30,70),
            new Vector3(288,-30,57), new Vector3(300,7,52), new Vector3(313,79,49),
            new Vector3(360,64,34), new Vector3(387,57,27), new Vector3(403,57,2),
            new Vector3(441,39,-37), new Vector3(465,52,-41), new Vector3(476,52,-41),
            new Vector3(490,-10,-40), new Vector3(552,-22,-52), new Vector3(569,-22,-78),
            new Vector3(599,-13,-72), new Vector3(641,9,-68), new Vector3(682,13,-57),
            new Vector3(701,-25,-55), new Vector3(792,-12,-43), new Vector3(827,6,-30),
            new Vector3(865,45,-36), new Vector3(891,45,-36), new Vector3(912,4,-32),
            new Vector3(982,8,-28), new Vector3(1001,14,-55), new Vector3(1045,18,-51),
            new Vector3(1075,18,-51), new Vector3(1103,-23,-51), new Vector3(1140,-23,-64),
            new Vector3(1199,-12,-69)
        };

        static float DuelX(int f, int index)
        {
            for (int i = 1; i < DuelTrack.Length; i++)
            {
                Vector3 a = DuelTrack[i-1], b = DuelTrack[i];
                if (f <= b.x) return Mathf.SmoothStep(a[index], b[index], Mathf.InverseLerp(a.x,b.x,f));
            }
            return DuelTrack[DuelTrack.Length-1][index];
        }

        IEnumerator RecordWingDuel()
        {
            Time.captureFramerate = 60;
            Directory.CreateDirectory(shotPath);
            Hud.CaptureClean = true;
            session.Spawn(HeroClass.Warrior);
            yield return null;
            HeroController w = GameSession.Hero;
            HeroController m = session.CreateProxyHero(HeroClassDef.Get(HeroClass.Mechanic), 62001, false);
            foreach (var h in new[] {w,m})
            {
                h.Rpg.Level = 9;
                h.Rpg.RecomputeStats();
                h.Rpg.Hp = h.Rpg.MaxHp;
                h.View.SetGear(0,false);
            }
            HideCanvases();
            foreach (Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
            var cam = Camera.main;
            var follow = FindFirstObjectByType<CameraFollow>();
            if (follow) follow.enabled = false;
            Vector2 home = FrostHollowMap.TileFeet(41,39,2f);
            bool skills = compareArg == "wing-duel-skills";
            int[] strikes = {94,114,134,156, 315,335,355,377, 490,510,530,547};
            int[] shots = {22,42,62, 190,208,226,244, 401,420,440,458, 813,835,860,1002};
            int hit = -100, hitStep = 0, lastStrike = -100;
            ushort bolt = 0;
            var audio = new List<float>(48000*2*20);
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            var end = new WaitForEndOfFrame();
            AudioRenderer.Start();
            var encoder = System.Environment.GetEnvironmentVariable("ZENONIA_CAPTURE_FFMPEG");
            System.Diagnostics.Process video = null;
            if (skills && !string.IsNullOrEmpty(encoder))
            {
                video = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo {
                    FileName=encoder, WorkingDirectory=shotPath, UseShellExecute=false, CreateNoWindow=true,
                    RedirectStandardInput=true, Arguments=$"-loglevel error -y -f rawvideo -pix_fmt rgb24 -s {Screen.width}x{Screen.height} -r 60 -i - -vf vflip -c:v libx264 -preset veryfast -crf 12 -pix_fmt yuv420p capture.mp4"
                });
            }
            for (int f=-24; f<(skills ? 1200 : 600); f++)
            {
                float wx = DuelX(f,1), mx = DuelX(f,2);
                Vector2 a = home + new Vector2(wx, 3*Mathf.Sin(f*.033f));
                Vector2 b = home + new Vector2(mx, -2*Mathf.Sin(f*.033f));
                int face = wx < mx ? 3 : 2;
                bool dash = (f>=81 && f<94) || (f>=288 && f<313) || (f>=476 && f<490) ||
                    (f>=682 && f<701) || (f>=891 && f<912);
                HeroPose wp = dash ? HeroPose.Dash : f>=hit && f<hit+8 ? HeroPose.Hurt :
                    Mathf.Abs(wx-DuelX(f-1,1))>.05f ? HeroPose.Walk : HeroPose.Idle;
                HeroPose mp = f<lastStrike+9 ? HeroPose.Hurt :
                    Mathf.Abs(mx-DuelX(f-1,2))>.05f ? HeroPose.Walk : HeroPose.Idle;
                int ws=0, ms=0;
                float wt=0, mt=0;
                for (int i=0;i<strikes.Length;i++)
                {
                    int age=f-strikes[i], duration=i%4==3 ? 33 : 20;
                    if (age<0 || age>=duration) continue;
                    wp=HeroPose.Attack; ws=i%4+1; wt=(float)age/duration;
                }
                for (int i=0;i<shots.Length;i++)
                {
                    int age=f-shots[i], step=i<3 ? i+1 : (i-3)%4+1;
                    int duration=step==4 ? 29 : 18;
                    if (age<0 || age>=duration) continue;
                    mp=HeroPose.Attack; ms=step; mt=(float)age/duration;
                }
                if (skills)
                {
                    if (f>=580 && f<630) { mp=HeroPose.Attack; ms=4; mt=(f-580)/50f; }
                    if (f>=772 && f<803) { mp=HeroPose.Attack; ms=3; mt=(f-772)/31f; }
                    if (f>=909 && f<945) { wp=HeroPose.Attack; ws=4; wt=(f-909)/36f; }
                    if (f>=1019 && f<1055) { mp=HeroPose.Attack; ms=4; mt=(f-1019)/36f; }
                    if (f>=1074 && f<1110) { wp=HeroPose.Attack; ws=4; wt=(f-1074)/36f; }
                }
                w.CaptureDuelPose(a,face,wp,ws,wt,3);
                m.CaptureDuelPose(b,5-face,mp,ms,mt,9);
                if (skills)
                {
                    switch (f)
                    {
                        case 29: m.PlaySkillFx(0,3,f,a); break;
                        case 101: w.PlaySkillFx(0,3,f,b); break;
                        case 151: w.PlaySkillFx(3,3,f,b); break;
                        case 215: m.PlaySkillFx(1,3,f,a); break;
                        case 321: w.PlaySkillFx(1,3,f,b); break;
                        case 375: m.PlaySkillFx(6,3,f,a); break;
                        case 431: m.PlaySkillFx(0,3,f,a); break;
                        case 500: w.PlaySkillFx(3,3,f,b); break;
                        case 580: m.PlaySkillFx(2,3,f,a); break;
                        case 682: HeroFx.ShadowTrail(a,b); break;
                        case 701: w.PlaySkillFx(5,3,f,b); break;
                        case 782: m.PlaySkillFx(4,3,f,a); break;
                        case 846: m.PlaySkillFx(1,3,f,a); break;
                        case 891: HeroFx.ShadowTrail(a,b); break;
                        case 912: w.PlaySkillFx(2,3,f,b); break;
                        case 1022: m.PlaySkillFx(7,3,f,a); break;
                        case 1075: w.PlaySkillFx(6,3,f,b); break;
                    }
                }
                if (f==81 || f==288 || f==476)
                    HeroFx.ShadowTrail(a,home+Vector2.right*DuelX(f==288 ? 313 : f+13,1));
                if (f<600 && ws>0 && Mathf.RoundToInt(wt*(ws==4?33:20))==6)
                {
                    HeroFx.LockSlash(w.Class,a,face==3?0:180,Vector2.Distance(a,b),w.View.FigureScale,w,ws);
                    HeroFx.MeleeLanded(w.Class,false,ws==4);
                    if (!skills) HeroFx.Hurt(b,ws==4?84:23+ws*4);
                    lastStrike=f;
                }
                if (System.Array.IndexOf(shots,f-5)>=0 && ms>0)
                {
                    Vector2 tip = HeroFx.CastTipFor(m.Class,ms,5-face,b,b+new Vector2(face==3?-12:12,14),m.View.FigureScale);
                    Vector2 delta = a+Vector2.up*16-tip;
                    m.PlayBoltFx(ms,tip,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,ms==4,++bolt);
                    hit=f+Mathf.Clamp(Mathf.RoundToInt(60*delta.magnitude/m.Class.Hits[ms-1].Bolt.Speed),1,16);
                    hitStep=ms;
                }
                if (f==hit)
                {
                    ComboProjectile.EndRemote(bolt,a+Vector2.up*16,hitStep==4,dash);
                    if (!dash && !skills) HeroFx.Hurt(a,hitStep==4?69:15+hitStep*3);
                }
                float center = 0;
                for (int j=-18;j<=18;j++) center+=(DuelX(f+j,1)+DuelX(f+j,2))/74f;
                cam.orthographicSize = 54+3*Mathf.Cos(f*.022f)+(skills ? Mathf.SmoothStep(2,27,Mathf.InverseLerp(530,650,f)) : 0);
                cam.transform.position = new Vector3(home.x+center,home.y+15,cam.transform.position.z);
                yield return end;
                if (f>=0 && video!=null) SaveInventory(null,video.StandardInput.BaseStream);
                else if (f>=0) Save(Path.Combine(shotPath,"frame_"+f.ToString("D5")+".png"));
                int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                var buf=new NativeArray<float>(n,Allocator.Temp);
                AudioRenderer.Render(buf);
                if (f>=0) for (int i=0;i<n;i++) audio.Add(buf[i]);
                buf.Dispose();
            }
            if (video!=null) { video.StandardInput.Close(); video.WaitForExit(); video.Dispose(); }
            AudioRenderer.Stop();
            WriteWav(Path.Combine(shotPath,"audio.wav"),audio,channels,AudioSettings.outputSampleRate);
            Application.Quit();
        }
    }
}
