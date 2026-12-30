using UnityEngine;
using System.Linq;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;

namespace NoodleWar
{
    public sealed class NWPracticeArt : MonoBehaviour
    {
        SquidVision vision;
        NookoXray xray;
        public void SplashInk()
        {
            if(!local)return;
            var eye=GetComponentInChildren<Camera>();
            if(!eye)return;
            if(!vision)vision=eye.gameObject.AddComponent<SquidVision>();
            vision.SplashInk();
        }
        void OnDisable(){ResumeRound();}
        NoodleInventory bag;
        GameObject shoot, eat, actor, shield;
        bool wasShielded;
        float until;
        Transform left, cup, gun;
        Vector3 handRest, gunRest, shootRest;
        Quaternion shootRestRotation;
        Transform meleePivot, meleeLeft, meleeRight;
        GameObject chopstick;
        Renderer[] launcherRenderers;
        Renderer[] offhandRenderers;
        bool[] launcherRestEnabled, offhandRestEnabled;
        Vector3 pivotRest, leftGripRest, rightGripRest;
        Quaternion pivotRotation, leftGripRotation, rightGripRotation;
        float meleeStarted = -10f;
        Quaternion handRotation;
        const float Duration = 1.15f;
        bool local;
        float recharge;
        public float ShieldCooldown => Mathf.Max(0f, recharge - Time.time);
        bool choosing;
        static int nextClass;
        static int roundNumber;
        float previousScale;
        int roundResult;
        CombatHealth health, rivalHealth;
        void ChooseRound()
        {
            choosing=true;
            previousScale=Time.timeScale;
            Time.timeScale=0;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
        void ResumeRound()
        {
            if(!choosing)return;
            choosing=false;
            Time.timeScale=previousScale;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
        static readonly string[] labels = {"Spicy","Chicken","Beef","Mushroom","Squid"};

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded;
            Setup();
        }
        static void Loaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => Setup();
        static void Setup()
        {
            foreach(var b in FindObjectsByType<NoodleInventory>(FindObjectsSortMode.None))
                if (!b.GetComponent<NWPracticeArt>()) b.gameObject.AddComponent<NWPracticeArt>();
        }
        static GameObject Model(string key, Transform parent)
        {
            var prefab=Resources.Load<GameObject>("NookoArt/"+key);
            if(!prefab) return null;
            var instance=Instantiate(prefab,parent,false);
            if(key=="Shoot" || key=="Eat")
                foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows=false;
                }
            return instance;
        }
        bool networkView;
        public void SetupView(Camera eye)
        {
                shoot=Model("Shoot",eye.transform);
                eat=Model("Eat",eye.transform);
                if(shoot)
                {
                    shoot.transform.localPosition=new Vector3(.135f,-.085f,.055f);
                    var launcherRoot=shoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("NOOKO_Launcher"));
                    NookoMeshCombiner.Combine(launcherRoot,false);
                    shootRest=shoot.transform.localPosition;
                    shootRestRotation=shoot.transform.localRotation;
                    var parts=shoot.GetComponentsInChildren<Transform>(true);
                    meleePivot=parts.FirstOrDefault(t=>t.name.StartsWith("Weapon_CTRL"));
                    meleeLeft=parts.FirstOrDefault(t=>t.name.StartsWith("Hand_L_CTRL"));
                    meleeRight=parts.FirstOrDefault(t=>t.name.StartsWith("Hand_R_CTRL"));
                    if(meleePivot){pivotRest=meleePivot.localPosition;pivotRotation=meleePivot.localRotation;}
                    if(meleeLeft){leftGripRest=meleeLeft.localPosition;leftGripRotation=meleeLeft.localRotation;}
                    if(meleeRight){rightGripRest=meleeRight.localPosition;rightGripRotation=meleeRight.localRotation;}
                    var launcher=parts.FirstOrDefault(t=>t.name.StartsWith("NOOKO_Launcher"));
                    launcherRenderers=launcher ? launcher.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                    launcherRestEnabled=System.Array.ConvertAll(launcherRenderers,r=>r.enabled);
                    offhandRenderers=meleeLeft ? meleeLeft.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                    offhandRestEnabled=System.Array.ConvertAll(offhandRenderers,r=>r.enabled);
                    if(meleeRight)
                    {
                        chopstick=Model("Chopstick",meleeRight);
                        if(chopstick)
                        {
                            chopstick.transform.localPosition=new Vector3(-.06f,-.015f,.025f);
                            chopstick.transform.localRotation=Quaternion.Euler(25f,0f,-12f);
                            var bounds=new Bounds(chopstick.transform.position,Vector3.zero);
                            foreach(var r in chopstick.GetComponentsInChildren<Renderer>(true))bounds.Encapsulate(r.bounds);
                            float longest=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
                            if(longest>.001f)chopstick.transform.localScale*=Mathf.Clamp(.43f/longest,.01f,100f);
                            chopstick.SetActive(false);
                        }
                    }
                }
                if(eat)
                {
                    eat.transform.localPosition=new Vector3(.135f,-.085f,.055f);
                    foreach(var anim in eat.GetComponentsInChildren<Animation>(true)) { anim.Stop(); anim.enabled=false; }
                    var nodes=eat.GetComponentsInChildren<Transform>(true);
                    left=nodes.FirstOrDefault(t=>t.name.StartsWith("Hand_L_CTRL"));
                    cup=nodes.FirstOrDefault(t=>t.name.Contains("NW_Spicy_Cup"));
                    gun=nodes.FirstOrDefault(t=>t.name.StartsWith("Weapon_CTRL"));
                    if(left && gun && cup)
                    {
                        handRest=left.localPosition;
                        handRotation=left.localRotation;
                        gunRest=gun.localPosition;
                        cup.localScale=Vector3.one;
                    }
                    eat.SetActive(false);
                }
                if(shoot)
                    foreach(var r in eye.GetComponentsInChildren<Renderer>())
                        if(!r.transform.IsChildOf(shoot.transform) && !(r is ParticleSystemRenderer)) r.enabled=false;
                var viewRenderer=eye.GetComponent<NookoViewModelCamera>() ?? eye.gameObject.AddComponent<NookoViewModelCamera>();
                viewRenderer.Setup(eye,shoot,eat);
                if(left && cup && gun && shoot)
                    foreach(var feedback in GetComponentsInChildren<NoodleFeedback>(true)) feedback.UseCustomMeal=true;
        }
        public void SetupLocalNetwork(Camera eye)
        {
            networkView=true;
            SetupView(eye);
        }
        void Start()
        {
            if(networkView)return;
            bag=GetComponent<NoodleInventory>();
            local=GetComponent<FirstPersonController>()!=null;
            if(local)
            {
                var eye=GetComponentInChildren<Camera>();
                if(!eye) return;
                SetupView(eye);
                bag.Eaten+=Eat;
                var rival=FindFirstObjectByType<PracticeRival>();
                if(rival) rivalHealth=rival.GetComponent<CombatHealth>();
                health=GetComponent<CombatHealth>();
                if(nextClass!=0)
                {
                    bag.ClassId=nextClass;
                    nextClass=0;
                    Cursor.lockState=CursorLockMode.Locked;
                    Cursor.visible=false;
                }
                else if(!NoodleTutorial.Active) { roundNumber=1; ChooseRound(); }
                var existingPickups=FindObjectsByType<NoodlePickup>(FindObjectsSortMode.None);
                if(existingPickups.Length>0)
                    for(int i=existingPickups.Length;i<ArenaRules.Count;i++)
                        Instantiate(existingPickups[0].gameObject,existingPickups[0].transform.parent);
                var pickups=FindObjectsByType<NoodlePickup>(FindObjectsSortMode.None).OrderBy(p=>p.transform.position.x).ToArray();
                Vector3[] sites;
                bool hasSites = ArenaRules.TryGetSites(transform.position, new Vector3[]{transform.position}, out sites);
                var randomPoints = hasSites ? ArenaRules.ChooseSites(sites, Mathf.Min(pickups.Length, ArenaRules.Count)) : null;
                if (!hasSites) Debug.LogError("Could not find twenty reachable noodle spawn sites.");
                for(int i=0;i<pickups.Length;i++)
                {
                    var p=pickups[i];
                    if(randomPoints != null && i<randomPoints.Length) p.transform.position=randomPoints[i];
                    p.SetSpawnSites(sites);
                    if(i<ArenaRules.Count) p.SetFlavor(ArenaRules.Flavor(i));
                    var packet=Model("noodles",p.Visual.transform);
                    if(!packet) continue;
                    foreach(var r in p.Visual.GetComponentsInChildren<Renderer>())
                        if(!r.transform.IsChildOf(packet.transform)) r.enabled=false;
                    foreach(var r in packet.GetComponentsInChildren<Renderer>())
                    {
                        bool use=r.name.Contains(labels[(int)p.Flavor]);
                        r.enabled=use;
                        if(!use) continue;
                        r.transform.localPosition=Vector3.zero;
                        r.sharedMaterial=Print(p.Flavor);
                    }
                    ArenaPresentation.FitPacket(packet);
                }
            }
            else if(GetComponent<PracticeRival>())
            {
                actor=Model("Classes",transform);
                if(actor)
                {
                    foreach(var r in GetComponentsInChildren<Renderer>())
                        if(!r.transform.IsChildOf(actor.transform) && !(r is ParticleSystemRenderer)) r.enabled=false;
                    foreach(var t in actor.GetComponentsInChildren<Transform>())
                        if(t.name.StartsWith("NOOKO_") && t.name!=actor.name && (t.name.Contains("Spicy") || t.name.Contains("Beef") || t.name.Contains("Mushroom"))) t.gameObject.SetActive(t.name.Contains("Mushroom"));
                    var face=Resources.Load<Texture2D>("NookoArt/CupFaceGreen");
                    if(face)
                        foreach(var part in actor.GetComponentsInChildren<Renderer>())
                            if(part.name.Contains("PrintedCup"))
                            {
                                var label=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                                label.mainTexture=face;
                                label.SetFloat("_Smoothness",.1f);
                                label.SetTexture("_EmissionMap",face);
                                label.SetColor("_EmissionColor",Color.white*.35f);
                                label.EnableKeyword("_EMISSION");
                                part.sharedMaterial=label;
                            }
                    gameObject.AddComponent<ArenaPresentation>().Bind(actor);
                }
            }
            shield=Model("shield",transform);
            if(shield) { shield.transform.localPosition=Vector3.up; shield.SetActive(false); }
        }
        internal static Material Print(NoodleFlavor f)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetFloat("_Cull",0);
            mat.SetFloat("_Smoothness",.08f);
            mat.doubleSidedGI=true;
            mat.mainTexture=Resources.Load<Texture2D>("NookoArt/"+labels[(int)f]);
            mat.SetTexture("_EmissionMap",mat.mainTexture);
            mat.SetColor("_EmissionColor",Color.white*.45f);
            mat.EnableKeyword("_EMISSION");
            return mat;
        }
        public void Eat(NoodleFlavor f)
        {
            if(!eat || !shoot || !left || !cup || !gun) return;
            NookoVfx.Play("Eating steam", transform.position + Vector3.up * 1.4f);
            foreach(var r in cup.GetComponentsInChildren<Renderer>(true))
                if(r.name.Contains("CupLabel")) r.sharedMaterial=Print(f);
            shoot.SetActive(false);
            eat.SetActive(true);
            until=Time.time+Duration;
            PoseMeal(0);
        }
        void PoseMeal(float t)
        {
            float lift=Mathf.SmoothStep(0,1,Mathf.Min(t/.42f,(1-t)/.38f));
            gun.localPosition=gunRest+new Vector3(.08f,-.065f,0)*lift;
            left.localPosition=handRest;
            left.localRotation=handRotation;
            var eye=eat.transform.parent;
            var target=eye.TransformPoint(new Vector3(-.072f,-.095f,.27f));
            var start=cup.position;
            left.rotation=Quaternion.AngleAxis(-32*lift,eye.right)*left.rotation;
            left.position+=Vector3.Lerp(start,target,lift)-cup.position;
            cup.gameObject.SetActive(t>.045f && t<.96f);
            cup.localScale=Vector3.one*Mathf.SmoothStep(0,1,Mathf.Min((t-.045f)/.14f,(.96f-t)/.14f));
        }
        static void Play(GameObject obj)
        {
            var a=obj.GetComponent<Animation>();
            if(a && a.clip) { a.Stop(); a.Play(a.clip.name); }
        }
        public void PlayMelee()
        {
            meleeStarted=Time.time;
            if(eat && eat.activeSelf) { eat.SetActive(false); if(shoot) shoot.SetActive(true); }
            if(shoot)
            {
                foreach(var anim in shoot.GetComponentsInChildren<Animation>(true))anim.Stop();
                shoot.transform.localPosition=shootRest;
                shoot.transform.localRotation=shootRestRotation;
                if(meleePivot){meleePivot.localPosition=pivotRest;meleePivot.localRotation=pivotRotation;}
                if(meleeLeft){meleeLeft.localPosition=leftGripRest;meleeLeft.localRotation=leftGripRotation;}
                if(meleeRight){meleeRight.localPosition=rightGripRest;meleeRight.localRotation=rightGripRotation;}
                if(chopstick)chopstick.SetActive(true);
                if(launcherRenderers!=null)foreach(var r in launcherRenderers)if(r)r.enabled=false;
                if(offhandRenderers!=null)foreach(var r in offhandRenderers)if(r)r.enabled=false;
            }
            var eye=GetComponentInChildren<Camera>();
            NookoSfx.Play("Melee swing", eye ? eye.transform.position : transform.position + Vector3.up);
        }
        public void PlayShot()
        {
            if(Time.time-meleeStarted<.6f)return;
            if(shoot && shoot.activeSelf) Play(shoot);
            var eye = GetComponentInChildren<Camera>();
            if(eye) NookoVfx.Play("Muzzle noodle pop", eye.transform.position + eye.transform.forward * .85f - eye.transform.up * .15f);
        }
        void Update()
        {
            if(!NoodleTutorial.Active && local && !choosing && health && rivalHealth && (health.Deaths>0 || rivalHealth.Deaths>0))
            {
                roundResult=health.Deaths==rivalHealth.Deaths?3:health.Deaths>0?2:1;
                ChooseRound();
            }
            if(local && !choosing && bag.ClassId==2 && Time.time>=recharge && bag.GetBoostRemaining(NoodleFlavor.Mushroom)<=0f && Keyboard.current?.qKey.wasPressedThisFrame==true && Cursor.lockState==CursorLockMode.Locked)
            {
                bag.ActivateShield();
                recharge=Time.time+12;
            }
            bool shielded = bag && bag.GetBoostRemaining(NoodleFlavor.Mushroom)>0;
            if(shield) shield.SetActive(shielded);
            if(shielded != wasShielded) NookoVfx.Play(shielded ? "Shield opening" : "Shield ending", transform.position + Vector3.up);
            wasShielded = shielded;
            if(local)
            {
                var eye = GetComponentInChildren<Camera>();
                if(eye)
                {
                    if(!xray) xray = eye.GetComponent<NookoXray>() ?? eye.gameObject.AddComponent<NookoXray>();
                    xray.SetReveal(bag.GetBoostRemaining(NoodleFlavor.Squid)>0);
                }
            }
            if(meleePivot && Time.time-meleeStarted<.6f)
            {
                float t=Mathf.Clamp01((Time.time-meleeStarted)/.6f);
                float draw=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/.2f));
                float strike=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-.2f)/.28f));
                float recover=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-.55f)/.45f));
                float swing=(draw*(1f-strike)+strike*.8f)*(1f-recover);
                meleePivot.localPosition=pivotRest+new Vector3(.035f,-.025f,.14f*strike)*swing;
                meleePivot.localRotation=pivotRotation*Quaternion.Euler(25f*swing,-12f*strike*swing,-18f*swing);
                if(meleeRight)
                {
                    meleeRight.localPosition=rightGripRest+new Vector3(.055f,.025f,.045f)*swing;
                    meleeRight.localRotation=rightGripRotation*Quaternion.Euler(-14f*swing,0f,-25f*swing);
                }
                if(meleeLeft)meleeLeft.localPosition=leftGripRest+new Vector3(-.06f,-.15f,-.04f)*swing;
            }
            else if(meleePivot && Time.time-meleeStarted<.7f)
            {
                meleePivot.localPosition=pivotRest;meleePivot.localRotation=pivotRotation;
                if(meleeLeft){meleeLeft.localPosition=leftGripRest;meleeLeft.localRotation=leftGripRotation;}
                if(meleeRight){meleeRight.localPosition=rightGripRest;meleeRight.localRotation=rightGripRotation;}
                if(chopstick)chopstick.SetActive(false);
                for(int i=0;launcherRenderers!=null&&i<launcherRenderers.Length;i++)if(launcherRenderers[i])launcherRenderers[i].enabled=launcherRestEnabled[i];
                for(int i=0;offhandRenderers!=null&&i<offhandRenderers.Length;i++)if(offhandRenderers[i])offhandRenderers[i].enabled=offhandRestEnabled[i];
            }
            if(eat && eat.activeSelf && Time.time>=until) { eat.SetActive(false); shoot.SetActive(true); }
            if(eat && eat.activeSelf) PoseMeal(1-(until-Time.time)/Duration);
        }
        void OnGUI()
        {
            if(!local) return;
            if(choosing)
            {
                NookoComicUI.ApplyGUI();
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                var previous = GUI.matrix;
                float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
                int selected = NookoComicUI.DrawClassSelection(roundResult==0 ? "Practice round" :
                    (roundResult==1 ? "Win" : roundResult==2 ? "Loss" : "Draw") + "  /  Round " + (roundNumber+1), -1, bag.ClassId);
                GUI.matrix = previous;
                if(selected>0)
                {
                    ResumeRound();
                    if(roundResult==0) bag.ClassId=selected;
                    else
                    {
                        roundNumber++;
                        nextClass=selected;
                        UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
                    }
                }
            }
        }
    }
}



















