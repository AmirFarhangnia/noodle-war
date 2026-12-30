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
        int phase;
        float healthBefore;
        float nextTrainingShot;
        bool reflected;
        bool meleeHit;
        PrototypeBlaster blaster;
        float aimTime;
        GameObject visionCover;
        bool ate;
        bool acquired;
        int shotsAtStep;
        float jumpBase;
        float targetHealth;
        int targetDeaths;
        readonly string[] instructions = {
            "WASD: walk at least 3 metres.", "Move the mouse to look around.", "SPACE: jump.",
            "Walk into the highlighted noodle. You can carry only one.",
            "LMB: shoot the training rival. Aim at its body. F: close-range gun bash (20 damage).",
            "Eat SPICY with E, then RUN 3 metres while its 10-second boost is active.",
            "Eat CHICKEN with E and restore the health you lost.",
            "Eat BEEF with E, pick up the next noodle, then fire TWO separate shots.",
            "Eat MUSHROOM with E, then use its shield to stop a training shot.",
            "Eat SQUID with E, then aim at the rival THROUGH the cover.",
            "CLASS 1 / SPICY: your class lasts the whole round. It is separate from the noodle you carry or eat. Spicy class is now selected: walk 3 metres to feel its faster movement.",
            "CLASS 2 / MUSHROOM: Press Q just before the training shot hits. Reflect it to finish this exercise. Q recharges in 12 seconds.",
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
            blaster=player.GetComponent<PrototypeBlaster>();
            if(blaster)blaster.MeleeHit+=OnMelee;
            PrototypeProjectile.ShieldReflected+=OnReflect;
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
        void OnMelee(){meleeHit=true;}
        void OnReflect(Transform defender){if(player && defender==player.transform)reflected=true;}
        void FireTrainingShot()
        {
            if(!blaster || !blaster.TutorialProjectilePrefab || !target)return;
            var origin=player.transform.position+player.transform.forward*2.7f+Vector3.up*1.25f;
            var shot=Instantiate(blaster.TutorialProjectilePrefab,origin,Quaternion.identity);
            shot.Flavor=NoodleFlavor.Beef;
            shot.Launch(target.transform,player.transform.position+Vector3.up*1.15f);
        }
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
            if(visionCover){Destroy(visionCover);visionCover=null;}
            step++;phase=0;aimTime=0;reflected=false;meleeHit=false;ate=false;acquired=false;shotsAtStep=bag.ShotsFired;
            if(step==2)jumpBase=player.transform.position.y;
            if(step==3)Supply(NoodleFlavor.Chicken);
            if(step>=5&&step<=9)
            {
                bag.ResetForRespawn();
                var flavors=new[]{NoodleFlavor.Spicy,NoodleFlavor.Chicken,NoodleFlavor.Beef,NoodleFlavor.Mushroom,NoodleFlavor.Squid};
                Supply(flavors[step-5]);
                if(step==6){var health=player.GetComponent<CombatHealth>();health.TakeDamage(40,false,null);healthBefore=health.CurrentHealth;}
                if(step==5)start=player.transform.position;
            }
            if(step==10){bag.ResetForRespawn();bag.ClassId=1;start=player.transform.position;}
            if(step==11){bag.ResetForRespawn();bag.ClassId=2;nextTrainingShot=Time.time+.2f;}
            if(step==12){bag.ResetForRespawn();bag.ClassId=3;Supply(NoodleFlavor.Chicken);}
        }
        void Update()
        {
            if(!bag || Online.PracticeReturn.Open)return;
            if(step==0 && Vector3.Distance(start,player.transform.position)>3)Next();
            else if(step==1 && Quaternion.Angle(lookStart,player.GetComponentInChildren<Camera>().transform.rotation)>30)Next();
            else if(step==2 && player.transform.position.y>jumpBase+.2f)Next();
            else if(step==3 && bag.HasNoodle)Next();
            else if(step==4 && target)
            {
                if(phase==0 && (target.CurrentHealth<targetHealth || target.Deaths>targetDeaths))
                {
                    phase=1;
                    var forward=Vector3.ProjectOnPlane(player.transform.forward,Vector3.up).normalized;
                    target.transform.position=player.transform.position+forward*1.6f;
                }
                if(phase==1 && meleeHit)Next();
            }
            else if(step==5 && ate && bag.GetBoostRemaining(NoodleFlavor.Spicy)>0 &&
                Vector3.Distance(start,player.transform.position)>3)Next();
            else if(step==6 && ate && player.GetComponent<CombatHealth>().CurrentHealth>healthBefore)Next();
            else if(step==7)
            {
                if(ate && phase==0){Supply(NoodleFlavor.Chicken);phase=1;}
                if(phase==1 && bag.HasNoodle){acquired=true;phase=2;}
                if(phase==2 && acquired && bag.ShotsFired-shotsAtStep>=2)Next();
                else if(phase==2 && acquired && !bag.HasNoodle){acquired=false;phase=1;Supply(NoodleFlavor.Chicken);}
            }
            else if(step==8 && ate)
            {
                if(reflected)Next();
                else if(bag.GetBoostRemaining(NoodleFlavor.Mushroom)>0)
                {
                    if(Time.time>=nextTrainingShot)
                    {
                        FireTrainingShot();
                        nextTrainingShot=Time.time+1.2f;
                    }
                }
                else {ate=false;phase=0;Supply(NoodleFlavor.Mushroom);}
            }
            else if(step==9 && ate)
            {
                if(phase==0 && target)
                {
                    var forward=Vector3.ProjectOnPlane(player.transform.forward,Vector3.up).normalized;
                    var side=Vector3.Cross(Vector3.up,forward).normalized;
                    target.transform.position=player.transform.position+forward*7+side*2.2f;
                    visionCover=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visionCover.name="Tutorial vision cover";
                    visionCover.transform.position=player.transform.position+forward*4+side*1.25f+Vector3.up*1.1f;
                    visionCover.transform.localScale=new Vector3(3.2f,2.4f,.35f);
                    visionCover.GetComponent<Renderer>().sharedMaterial=NWPracticeArt.Print(NoodleFlavor.Squid);
                    phase=1;
                }
                if(phase==1 && target && bag.GetBoostRemaining(NoodleFlavor.Squid)>0)
                {
                    var eye=player.GetComponentInChildren<Camera>().transform;
                    var direction=(target.transform.position+Vector3.up-eye.position).normalized;
                    aimTime=Vector3.Dot(eye.forward,direction)>.97f?aimTime+Time.deltaTime:0;
                    if(aimTime>.6f)Next();
                }
                else if(phase==1 && bag.GetBoostRemaining(NoodleFlavor.Squid)<=0)
                {ate=false;phase=0;Destroy(visionCover);visionCover=null;Supply(NoodleFlavor.Squid);}
            }
            else if(step==10&&Vector3.Distance(start,player.transform.position)>3)Next();
            else if(step==11)
            {
                if(reflected)Next();
                else if(bag.GetBoostRemaining(NoodleFlavor.Mushroom)>0 && Time.time>=nextTrainingShot)
                {FireTrainingShot();nextTrainingShot=Time.time+1.2f;}
            }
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
            GUI.Label(new Rect(56,181,472,h+4),step==4&&phase==1?"Move close to the rival and press F to bash it.":instructions[step],text);
            if(step==13)
            {
                Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
                if(GUI.Button(new Rect(56,193+h,472,52),"BACK TO MENU"))SceneManager.LoadScene("MainMenu");
            }
            var eye=player.GetComponentInChildren<Camera>();
            Transform marked=step==4&&target?target.transform:pickup&&pickup.gameObject.activeInHierarchy&&!bag.HasNoodle?pickup.transform:null;
            if(marked&&eye&&step<13)
            {
                var visual=marked.GetComponentInChildren<Renderer>();
                var anchor=visual ? new Vector3(visual.bounds.center.x,visual.bounds.max.y+.18f,visual.bounds.center.z) : marked.position+Vector3.up;
                var point=eye.WorldToScreenPoint(anchor);
                if(point.z>0)
                {
                    float x=Mathf.Clamp((point.x-offset.x)/scale-90,8,1412);
                    float y=Mathf.Clamp((Screen.height-point.y-offset.y)/scale-42,8,850);
                    Paint(new Rect(x,y,180,34),NookoComicUI.Ink);
                    var marker=new GUIStyle(counter){alignment=TextAnchor.MiddleCenter,fontSize=17};
                    marker.normal.textColor=NookoComicUI.Paper;
                    GUI.Label(new Rect(x,y,180,34),step==4?"TRAINING RIVAL":"PICK UP NOODLE",marker);
                }
            }
            GUI.matrix=old;
        }
        void OnDestroy(){if(bag)bag.Eaten-=OnEat;PrototypeProjectile.ShieldReflected-=OnReflect;if(blaster)blaster.MeleeHit-=OnMelee;if(visionCover)Destroy(visionCover);}
    }
}







