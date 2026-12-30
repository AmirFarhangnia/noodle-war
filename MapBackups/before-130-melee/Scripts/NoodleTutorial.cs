using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace NoodleWar
{
    public sealed class NoodleTutorial : MonoBehaviour
    {
        public static bool Requested;
        public static bool Active => Requested && SceneManager.GetActiveScene().name == "GrayboxArena";
        FirstPersonController player;
        NoodleInventory bag;
        NoodlePickup pickup;
        CombatHealth target;
        Vector3 start;
        Quaternion lookStart;
        int step;
        bool ate;
        bool acquired;
        int shotsAtStep;
        float jumpBase;
        float targetHealth;
        int targetDeaths;
        readonly string[] instructions = {
            "WASD: walk at least 3 metres.", "Move the mouse to look around.", "SPACE: jump.",
            "Walk into the highlighted noodle. You can carry only one.",
            "LMB: shoot the training rival. Aim at its body.",
            "Pick up SPICY, then press E: speed boost for 10 seconds.",
            "Pick up CHICKEN, then E: restore 30 HP, up to 200.",
            "Pick up BEEF, then E: your next noodle gives two separate shots.",
            "Pick up MUSHROOM, then E: reflect attacks for 5 seconds.",
            "Pick up SQUID, then E: reveal the rival behind obstacles for 7 seconds.",
            "CLASS 1 / SPICY: your class lasts the whole round. It is separate from the noodle you carry or eat. Spicy class is now selected: walk 3 metres to feel its faster movement.",
            "CLASS 2 / MUSHROOM: Mushroom class is now selected. Press Q to reflect incoming shots. Q recharges in 12 seconds. Eating a mushroom noodle gives a separate 5-second shield.",
            "CLASS 3 / BEEF: Beef class is now selected. Each noodle gives TWO separate shots. Pick up the noodle and click LMB twice. Eating beef as this class heals 30 HP instead of adding more shots.",
            "Training complete! Online matches have 2–4 players, 150-second rounds and no mid-round respawn. Most kills wins. TAB shows scores; ESC opens the menu."
        };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded += Loaded; }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "GrayboxArena") { Requested = false; return; }
            if (Requested) new GameObject("Interactive Tutorial").AddComponent<NoodleTutorial>();
        }
        System.Collections.IEnumerator Start()
        {
            yield return null;
            player=FindAnyObjectByType<FirstPersonController>();
            if(!player){Requested=false;Destroy(gameObject);yield break;}
            bag=player.GetComponent<NoodleInventory>();
            bag.Eaten+=OnEat;
            start=player.transform.position;
            lookStart=player.GetComponentInChildren<Camera>().transform.rotation;
            foreach(var p in FindObjectsByType<NoodlePickup>(FindObjectsSortMode.None))
            { if(!pickup) pickup=p; p.gameObject.SetActive(false); }
            var rival=FindAnyObjectByType<PracticeRival>();
            if(rival)
            {
                rival.enabled=false;
                var agent=rival.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if(agent)agent.enabled=false;
                target=rival.GetComponent<CombatHealth>();
                if(UnityEngine.AI.NavMesh.SamplePosition(player.transform.position+player.transform.forward*6,out var spot,3,UnityEngine.AI.NavMesh.AllAreas))
                    rival.transform.position=spot.position;
                targetHealth=target.CurrentHealth;targetDeaths=target.Deaths;
            }
        }
        void OnEat(NoodleFlavor flavor){ate=true;}
        void Supply(NoodleFlavor flavor)
        {
            if(!pickup)return;
            pickup.ResetTutorialPickup();
            pickup.SetFlavor(flavor);
            var guess=player.transform.position+Vector3.ProjectOnPlane(player.transform.forward,Vector3.up).normalized*2;
            if(UnityEngine.AI.NavMesh.SamplePosition(guess,out var spot,3,UnityEngine.AI.NavMesh.AllAreas)) guess=spot.position;
            pickup.transform.position=guess;
            foreach(var r in pickup.Visual.GetComponentsInChildren<Renderer>(true))
                if(r.enabled)r.sharedMaterial=NWPracticeArt.Print(flavor);
            pickup.gameObject.SetActive(true);
        }
        void Next()
        {
            step++;ate=false;acquired=false;shotsAtStep=bag.ShotsFired;
            if(step==2)jumpBase=player.transform.position.y;
            if(step==3)Supply(NoodleFlavor.Chicken);
            if(step>=5&&step<=9)
            {
                bag.ResetForRespawn();
                var flavors=new[]{NoodleFlavor.Spicy,NoodleFlavor.Chicken,NoodleFlavor.Beef,NoodleFlavor.Mushroom,NoodleFlavor.Squid};
                Supply(flavors[step-5]);
                if(step==6)player.GetComponent<CombatHealth>().TakeDamage(60,false,null);
            }
            if(step==10){bag.ResetForRespawn();bag.ClassId=1;start=player.transform.position;}
            if(step==11){bag.ResetForRespawn();bag.ClassId=2;}
            if(step==12){bag.ResetForRespawn();bag.ClassId=3;Supply(NoodleFlavor.Chicken);}
        }
        void Update()
        {
            if(!bag || Online.PracticeReturn.Open)return;
            if(step==0 && Vector3.Distance(start,player.transform.position)>3)Next();
            else if(step==1 && Quaternion.Angle(lookStart,player.GetComponentInChildren<Camera>().transform.rotation)>30)Next();
            else if(step==2 && player.transform.position.y>jumpBase+.2f)Next();
            else if(step==3 && bag.HasNoodle)Next();
            else if(step==4 && target && (target.CurrentHealth<targetHealth || target.Deaths>targetDeaths))Next();
            else if(step>=5&&step<=9&&ate)Next();
            else if(step==10&&Vector3.Distance(start,player.transform.position)>3)Next();
            else if(step==11&&bag.GetBoostRemaining(NoodleFlavor.Mushroom)>0)Next();
            else if(step==12)
            {
                if(bag.HasNoodle)acquired=true;
                if(acquired&&!bag.HasNoodle&&bag.ShotsFired-shotsAtStep>=2)Next();
                else if(acquired&&!bag.HasNoodle){acquired=false;Supply(NoodleFlavor.Chicken);}
            }
        }
        static void Paint(Rect area, Color color)
        {
            var old=GUI.color; GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture); GUI.color=old;
        }
        void OnGUI()
        {
            if(!bag||Online.PracticeReturn.Open)return;
            NookoComicUI.ApplyGUI();
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            Vector2 offset=new Vector2((Screen.width-1600*scale)*.5f,(Screen.height-900*scale)*.5f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(offset.x,offset.y,0),Quaternion.identity,Vector3.one*scale);
            var title=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("NookoUI/Bangers"),fontSize=28,alignment=TextAnchor.MiddleLeft};
            title.normal.textColor=NookoComicUI.Red;
            var counter=new GUIStyle(GUI.skin.label){fontSize=18,alignment=TextAnchor.MiddleRight};
            counter.normal.textColor=NookoComicUI.Ink;
            var text=new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=22,alignment=TextAnchor.UpperLeft};
            text.normal.textColor=NookoComicUI.Ink;
            float h=text.CalcHeight(new GUIContent(instructions[step]),472);
            float height=86+h+(step==13?76:0);
            Rect panel=new Rect(32,100,520,height);
            Paint(new Rect(panel.x+5,panel.y+6,panel.width,panel.height),new Color(.06f,.10f,.09f,.35f));
            Paint(panel,NookoComicUI.Ink);
            Paint(new Rect(35,103,514,height-6),NookoComicUI.Paper);
            Paint(new Rect(35,103,514,5),NookoComicUI.Yellow);
            GUI.Label(new Rect(56,117,320,36),step==13?"YOU'RE READY!":step>=10?"CLASS TRAINING":"NOODLE TRAINING",title);
            GUI.Label(new Rect(422,119,104,30),(step+1)+" / "+instructions.Length,counter);
            Paint(new Rect(56,162,472,3),new Color(.84f,.81f,.71f));
            Paint(new Rect(56,162,472*(step+1)/instructions.Length,3),NookoComicUI.Red);
            GUI.Label(new Rect(56,181,472,h+4),instructions[step],text);
            if(step==13)
            {
                Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
                if(GUI.Button(new Rect(56,193+h,472,52),"BACK TO MENU"))SceneManager.LoadScene("MainMenu");
            }
            var eye=player.GetComponentInChildren<Camera>();
            Transform marked=step==4&&target?target.transform:pickup&&pickup.gameObject.activeInHierarchy&&!bag.HasNoodle?pickup.transform:null;
            if(marked&&eye&&step<13)
            {
                var point=eye.WorldToScreenPoint(marked.position+Vector3.up);
                if(point.z>0)
                {
                    float x=Mathf.Clamp((point.x-offset.x)/scale-90,580,1390);
                    float y=Mathf.Clamp((Screen.height-point.y-offset.y)/scale-36,165,650);
                    Paint(new Rect(x,y,180,34),NookoComicUI.Ink);
                    var marker=new GUIStyle(counter){alignment=TextAnchor.MiddleCenter,fontSize=17};
                    marker.normal.textColor=NookoComicUI.Paper;
                    GUI.Label(new Rect(x,y,180,34),step==4?"TRAINING RIVAL":"PICK UP NOODLE",marker);
                }
            }
            GUI.matrix=old;
        }
        void OnDestroy(){if(bag)bag.Eaten-=OnEat;}
    }
}







