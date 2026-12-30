using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NoodleWar.Vfx3D.Editor
{
    public static class NativeVfxBuilder
    {
        const string Folder = "Assets/NoodleWar/VFX3D";
        static readonly Color Cream = new Color(1,.93f,.68f);
        static readonly Color Gold = new Color(1,.67f,.08f);
        static readonly Color Red = new Color(.92f,.19f,.07f);
        static readonly Color Green = new Color(.4f,.78f,.24f);
        static readonly Color Teal = new Color(.12f,.72f,.67f);
        static readonly Color Blue = new Color(.08f,.18f,.29f);
        static readonly Color Beef = new Color(.66f,.30f,.11f);
        static Material particle, ringMat, shieldMat;
        static Mesh puff, shard, noodle, torus, flash, cross;
        static readonly List<ParticleSystem> systems = new List<ParticleSystem>();

        [MenuItem("Noodle War/3D VFX/Create gallery and prefabs")]
        public static string Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building VFX assets.");
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("The active scene has unsaved edits.");
            Directory.CreateDirectory(Folder + "/Materials");
            Directory.CreateDirectory(Folder + "/Meshes");
            Directory.CreateDirectory(Folder + "/Prefabs");
            AssetDatabase.Refresh();
            var shader = Shader.Find("NOOKO/VFX3D/Toon Mesh Particle");
            var shieldShader = Shader.Find("NOOKO/Comic Shield");
            if (!shader || !shieldShader) throw new InvalidOperationException("VFX shaders must compile first.");
            particle = MaterialAsset("Mesh particles", shader, Color.white);
            ringMat = MaterialAsset("Spicy shockwave", shader, Red);
            shieldMat = MaterialAsset("Mushroom spherical shield", shieldShader, Green);
            puff = MeshAsset("Faceted puff", Sphere(8,5));
            shard = MeshAsset("Paper chip", new Mesh
            {
                vertices = new[]{new Vector3(-.5f,-.2f,0),new Vector3(.5f,0,0),new Vector3(0,.35f,0),new Vector3(0,0,.2f)},
                triangles = new[]{0,2,1,0,1,3,1,2,3,2,0,3}
            });
            noodle = MeshAsset("Curled noodle", Noodle());
            torus = MeshAsset("Volumetric shock ring", Torus());
            flash = MeshAsset("Extruded muzzle star", Star());
            cross = MeshAsset("Healing plus", Plus());

            var prefabs = new List<string>();
            for(int i=0;i<20;i++)prefabs.Add(Effect(i));
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "NookoVfxGallery";
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.70f,.75f,.76f);
            RenderSettings.fog = false;
            var sun = new GameObject("Soft afternoon key").AddComponent<Light>();
            sun.type = LightType.Directional;sun.intensity = 1.15f;sun.color = new Color(1,.93f,.78f);
            sun.transform.rotation=Quaternion.Euler(48,-35,0);sun.shadows=LightShadows.Soft;
            var groundMat = MaterialAsset("Gallery stone",Shader.Find("Universal Render Pipeline/Lit"),new Color(.72f,.73f,.64f));
            var darkMat = MaterialAsset("Gallery teal",Shader.Find("Universal Render Pipeline/Lit"),new Color(.08f,.19f,.18f));
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Review courtyard";
            ground.transform.localScale=Vector3.one*2;ground.transform.position=Vector3.down*.06f;ground.GetComponent<Renderer>().sharedMaterial=groundMat;
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);plinth.name="Character scale reference";
            plinth.transform.position=new Vector3(0,-.12f,0);plinth.transform.localScale=new Vector3(2,.12f,2);plinth.GetComponent<Renderer>().sharedMaterial=darkMat;
            for(int x=-5;x<=5;x++)for(int z=-5;z<=5;z++)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);tile.name="Courtyard grout";
                tile.transform.position=new Vector3(x*1.6f,-.04f,z*1.6f);tile.transform.localScale=new Vector3(1.58f,.05f,1.58f);
                tile.GetComponent<Renderer>().sharedMaterial=groundMat;UnityEngine.Object.DestroyImmediate(tile.GetComponent<Collider>());
            }
            var cam = new GameObject("VFX review camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            cam.tag="MainCamera";cam.fieldOfView=47;cam.nearClipPlane=.05f;cam.farClipPlane=50;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.70f,.82f,.83f);
            cam.transform.position=new Vector3(-3.1f,2.4f,-5.7f);cam.transform.LookAt(new Vector3(0,1,0));

            var gallery = new GameObject("NOOKO 3D FX Gallery").AddComponent<NativeVfxGallery>();
            gallery.view=cam;gallery.selected=8;
            var cupAsset=Resources.Load<GameObject>("NookoArt/Classes");
            if(cupAsset)
            {
                var cup=(GameObject)PrefabUtility.InstantiatePrefab(cupAsset);cup.name="NOOKO model · visual reference only";
                foreach(Transform child in cup.transform)child.gameObject.SetActive(child.name.Contains("Mushroom"));
                foreach(var behaviour in cup.GetComponentsInChildren<Animator>(true))behaviour.enabled=false;
                foreach(var anim in cup.GetComponentsInChildren<Animation>(true))anim.enabled=false;
                foreach(var c in cup.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
                var renderers=cup.GetComponentsInChildren<Renderer>().Where(r=>r.gameObject.activeInHierarchy).ToArray();
                if(renderers.Length>0)
                {
                    var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    cup.transform.localScale*=1.8f/Mathf.Max(.001f,bounds.size.y);
                    bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    cup.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                }
                cup.transform.rotation=Quaternion.Euler(0,180,0);gallery.cup=cup.transform;
            }
            gallery.examples=new NativeComicEffect[prefabs.Count];
            for(int i=0;i<prefabs.Count;i++)
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i]);
                if(!asset)throw new InvalidOperationException("Missing effect prefab: "+prefabs[i]);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);
                go.transform.position=new Vector3(0,1,0);go.SetActive(false);
                gallery.examples[i]=go.GetComponent<NativeComicEffect>();
            }
            EditorSceneManager.SaveScene(scene,Folder+"/NookoVfxGallery.unity");
            Selection.activeGameObject=gallery.gameObject;
            AssetDatabase.SaveAssets();
            return "Created "+prefabs.Count+" native mesh-particle prefabs and NookoVfxGallery.unity";
        }

        static Material MaterialAsset(string name,Shader shader,Color color)
        {
            string path=Folder+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
            mat.shader=shader;
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",color);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.12f);
            EditorUtility.SetDirty(mat);return mat;
        }

        static Mesh MeshAsset(string name,Mesh mesh)
        {
            mesh.name=name;mesh.RecalculateNormals();mesh.RecalculateBounds();
            // Explicit white vertex colours are required by the mesh-particle shader.
            mesh.colors=Enumerable.Repeat(Color.white,mesh.vertexCount).ToArray();
            string path=Folder+"/Meshes/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);return existing;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }

        static string Effect(int index)
        {
            string[] names={"Muzzle noodle pop","Projectile noodle wisps","Chicken surface hit","Spicy blast","Beef heavy hit","Mushroom impact","Squid ink splash","Shield opening","Shield active","Shield reflection","Shield ending","Eating steam","Chicken heal","Beef second shot","Spicy speed","Squid X-ray scan","Noodle pickup","Spawn burst","Elimination puff","Landing dust"};
            var root=new GameObject(names[index]);var fx=root.AddComponent<NativeComicEffect>();
            fx.displayName=names[index];fx.purpose="3D mesh particles · Orbit with O · Replay with Space · Inspect each effect using the arrows";
            fx.lifetime=.95f;systems.Clear();
            switch(index)
            {
                case 0:
                    fx.lifetime=.24f;Emit(root,"Muzzle petals",flash,Gold,5,.12f,.13f,.32f,2,0,ParticleSystemShapeType.Cone,18,.04f);
                    Emit(root,"Noodle crumbs",noodle,Cream,7,.26f,.22f,.08f,2.5f,.2f,ParticleSystemShapeType.Cone,28,.02f);break;
                case 1:
                    fx.sustained=true;Trail(root,noodle,Gold,12,.32f,.11f);break;
                case 2:
                    Hit(root,Gold,14,.35f);break;
                case 3:
                    fx.lifetime=.95f;Emit(root,"Outer hot puff",puff,Red,14,.65f,.14f,.55f,1.3f,-.05f);
                    Emit(root,"Golden core",puff,Gold,9,.40f,.07f,.45f,.8f,-.1f);
                    Emit(root,"Orange hot lobes",puff,new Color(1,.43f,.04f),9,.55f,.26f,.34f,1.4f,-.06f);
                    Emit(root,"Noodle fragments",noodle,Cream,17,.75f,.05f,.16f,2.7f,.6f);
                    Wave(fx,root,3f,Red);break;
                case 4:
                    Hit(root,Beef,8,.42f);Emit(root,"Heavy paper pieces",shard,Gold,6,.6f,.06f,.19f,2.5f,.9f);break;
                case 5:
                    Hit(root,Green,13,.4f);Wave(fx,root,1.1f,Green);break;
                case 6:
                    Emit(root,"Ink globs",puff,Blue,17,.65f,.07f,.26f,2.7f,.4f);
                    Emit(root,"Teal droplets",puff,Teal,9,.4f,.04f,.09f,3.2f,.6f);break;
                case 7:
                case 8:
                    fx.lifetime=.9f;fx.sustained=index==8;
                    var shield=GameObject.CreatePrimitive(PrimitiveType.Sphere);shield.name="Actual spherical shield";shield.transform.SetParent(root.transform,false);shield.transform.localScale=new Vector3(2.2f,2.4f,2.2f);
                    UnityEngine.Object.DestroyImmediate(shield.GetComponent<Collider>());fx.shield=shield.GetComponent<Renderer>();fx.shield.sharedMaterial=shieldMat;
                    if(index==7)Emit(root,"Shield assembly fragments",shard,Green,16,.6f,.5f,.08f,.8f,0);
                    break;
                case 9:
                    fx.lifetime=.48f;Emit(root,"Deflection sparks",shard,Green,15,.35f,.04f,.14f,3.4f,.1f,ParticleSystemShapeType.Cone,35,.02f);
                    Emit(root,"Returned noodle accent",noodle,Cream,5,.32f,.02f,.16f,4,0,ParticleSystemShapeType.Cone,10,.01f);Wave(fx,root,1.1f,Green);break;
                case 10:
                    fx.lifetime=.72f;Emit(root,"Falling shield facets",shard,Green,22,.55f,.65f,.17f,.8f,.9f);break;
                case 11:
                    fx.lifetime=1.1f;Emit(root,"Steam puffs",puff,Cream,12,.75f,.08f,.18f,.75f,-.16f,ParticleSystemShapeType.Cone,17,.10f);break;
                case 12:
                    fx.lifetime=1.1f;Emit(root,"Rising health crosses",cross,Green,5,.85f,.2f,.2f,.7f,-.14f,ParticleSystemShapeType.Cone,14,.20f);
                    Emit(root,"Chicken warmth",puff,Gold,6,.55f,.16f,.12f,.6f,-.08f);break;
                case 13:
                    fx.lifetime=.8f;Emit(root,"Two noodle coils",noodle,Gold,2,.6f,.05f,.40f,1.0f,-.08f,ParticleSystemShapeType.Cone,25,.15f);
                    Emit(root,"Beef flecks",shard,Beef,8,.4f,.25f,.07f,1.2f,0);break;
                case 14:
                    fx.sustained=true;Trail(root,shard,Red,18,.35f,.13f);break;
                case 15:
                    fx.lifetime=1.1f;Wave(fx,root,5f,Teal);Emit(root,"Scan markers",shard,Teal,12,.65f,.8f,.06f,.25f,0);break;
                case 16:
                    Emit(root,"Packet pickup fragments",shard,Gold,12,.55f,.10f,.12f,1.8f,.45f);Emit(root,"Noodle curl",noodle,Cream,5,.48f,.1f,.12f,1.2f,.3f);break;
                case 17:
                    Emit(root,"Spawn curls",noodle,Teal,15,.8f,.3f,.16f,1.5f,-.06f);Wave(fx,root,2.4f,Teal);break;
                case 18:
                    fx.lifetime=1.25f;Emit(root,"Cream noodle steam",puff,Cream,18,.9f,.3f,.48f,1.2f,-.12f);
                    Emit(root,"Noodle spill",noodle,Gold,22,.95f,.25f,.19f,2.2f,.8f);
                    Emit(root,"Paper label fragments",shard,Red,12,.7f,.3f,.15f,1.8f,.4f);break;
                case 19:
                    fx.lifetime=.55f;Emit(root,"Landing dust",puff,new Color(.72f,.65f,.48f),9,.4f,.2f,.22f,.8f,0);break;
            }
            fx.particles=systems.ToArray();root.SetActive(false);
            string path=Folder+"/Prefabs/"+names[index]+".prefab";
            PrefabUtility.SaveAsPrefabAsset(root,path);
            UnityEngine.Object.DestroyImmediate(root);return path;
        }

        static void Hit(GameObject root,Color color,int count,float life)
        {
            Emit(root,"Impact crumbs",shard,color,count,life,.03f,.12f,2.7f,.4f);
            Emit(root,"Soft mesh puff",puff,Cream,5,life+.15f,.03f,.22f,.9f,-.08f);
            Emit(root,"Noodle shavings",noodle,Gold,4,life+.1f,.02f,.12f,2.0f,.3f);
        }

        static ParticleSystem Emit(GameObject parent,string name,Mesh mesh,Color color,int count,float life,float radius,float size,float speed,float gravity,ParticleSystemShapeType shapeType=ParticleSystemShapeType.Sphere,float angle=25,float coneRadius=0)
        {
            var go=new GameObject(name);go.transform.SetParent(parent.transform,false);
            go.transform.localRotation=shapeType==ParticleSystemShapeType.Cone?Quaternion.Euler(-90,0,0):Quaternion.identity;
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.duration=Mathf.Max(.1f,life);m.loop=false;m.playOnAwake=false;
            m.startLifetime=new ParticleSystem.MinMaxCurve(life*.65f,life);m.startSpeed=new ParticleSystem.MinMaxCurve(speed*.6f,speed);
            m.startSize=new ParticleSystem.MinMaxCurve(size*.7f,size*1.3f);m.startColor=new ParticleSystem.MinMaxGradient(color,Color.Lerp(color,Cream,.25f));
            m.gravityModifier=gravity;m.maxParticles=96;m.simulationSpace=ParticleSystemSimulationSpace.World;m.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            m.startRotation3D=true;m.startRotationX=new ParticleSystem.MinMaxCurve(0,6.28f);m.startRotationY=new ParticleSystem.MinMaxCurve(0,6.28f);m.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);
            var shape=ps.shape;shape.enabled=true;shape.shapeType=shapeType;shape.radius=coneRadius>0?coneRadius:radius;shape.angle=angle;
            var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
            var sizes=ps.sizeOverLifetime;sizes.enabled=true;sizes.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(.16f,1),new Keyframe(.68f,.75f),new Keyframe(1,0)));
            var colours=ps.colorOverLifetime;colours.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.65f),new GradientAlphaKey(0,1)});colours.color=gradient;
            var rotate=ps.rotationOverLifetime;rotate.enabled=true;rotate.separateAxes=true;rotate.x=.6f;rotate.y=1.1f;rotate.z=.9f;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=mesh;renderer.sharedMaterial=MaterialAsset("Mesh "+ColorUtility.ToHtmlStringRGB(color),particle.shader,color);renderer.enableGPUInstancing=false;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.Color});
            systems.Add(ps);return ps;
        }

        static void Trail(GameObject root,Mesh mesh,Color color,float rate,float life,float size)
        {
            var ps=Emit(root,"Continuous mesh trail",mesh,color,0,life,.18f,size,.65f,0);
            var main=ps.main;main.loop=true;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=ps.emission;emission.SetBursts(Array.Empty<ParticleSystem.Burst>());emission.rateOverTime=rate*.25f;emission.rateOverDistance=rate;
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.x=0;velocity.y=0;velocity.z=1.8f;
        }

        static void Wave(NativeComicEffect fx,GameObject root,float diameter,Color color)
        {
            var go=new GameObject("Expanding 3D ground ring",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root.transform,false);go.transform.localPosition=new Vector3(0,-.96f,0);
            go.GetComponent<MeshFilter>().sharedMesh=torus;var mat=MaterialAsset("Ring "+ColorUtility.ToHtmlStringRGB(color),particle.shader,color);go.GetComponent<Renderer>().sharedMaterial=mat;
            fx.shockwave=go.transform;fx.waveEnd=new Vector3(diameter,.05f,diameter);
        }

        static Mesh Sphere(int segments,int rings)
        {
            var v=new List<Vector3>();var tri=new List<int>();
            for(int y=0;y<rings;y++)for(int x=0;x<segments;x++){
                float a=x*Mathf.PI*2/segments,b=(x+1)*Mathf.PI*2/segments,p=y*Mathf.PI/rings,q=(y+1)*Mathf.PI/rings;
                Vector3 p0=new Vector3(Mathf.Sin(p)*Mathf.Cos(a),Mathf.Cos(p),Mathf.Sin(p)*Mathf.Sin(a))*.5f;
                Vector3 p1=new Vector3(Mathf.Sin(q)*Mathf.Cos(a),Mathf.Cos(q),Mathf.Sin(q)*Mathf.Sin(a))*.5f;
                Vector3 p2=new Vector3(Mathf.Sin(q)*Mathf.Cos(b),Mathf.Cos(q),Mathf.Sin(q)*Mathf.Sin(b))*.5f;
                Vector3 p3=new Vector3(Mathf.Sin(p)*Mathf.Cos(b),Mathf.Cos(p),Mathf.Sin(p)*Mathf.Sin(b))*.5f;
                int i=v.Count;v.AddRange(new[]{p0,p2,p1,p0,p3,p2});for(int k=0;k<6;k++)tri.Add(i+k);
            }
            return new Mesh{vertices=v.ToArray(),triangles=tri.ToArray()};
        }

        static Mesh Torus()
        {
            var v=new List<Vector3>();var t=new List<int>();const int steps=64,sides=6;
            for(int i=0;i<=steps;i++)for(int j=0;j<=sides;j++){
                float a=i*Mathf.PI*2/steps,b=j*Mathf.PI*2/sides,r=.5f+.026f*Mathf.Cos(b);
                v.Add(new Vector3(Mathf.Cos(a)*r,Mathf.Sin(b)*.5f,Mathf.Sin(a)*r));
                if(i<steps&&j<sides){int k=i*(sides+1)+j;t.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});}
            }
            return new Mesh{vertices=v.ToArray(),triangles=t.ToArray()};
        }

        static Mesh Noodle()
        {
            var v=new List<Vector3>();var t=new List<int>();const int steps=18,sides=6;
            for(int i=0;i<=steps;i++)for(int j=0;j<=sides;j++){
                float a=i*5.2f/steps,b=j*Mathf.PI*2/sides,r=.24f+.065f*Mathf.Cos(b);
                v.Add(new Vector3(Mathf.Cos(a)*r,(float)i/steps*.28f-.14f+Mathf.Sin(b)*.065f,Mathf.Sin(a)*r));
                if(i<steps&&j<sides){int k=i*(sides+1)+j;t.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});}
            }
            return new Mesh{vertices=v.ToArray(),triangles=t.ToArray()};
        }

        static Mesh Star()
        {
            var v=new List<Vector3>{new Vector3(0,0,-.04f),new Vector3(0,0,.04f)};var t=new List<int>();
            for(int i=0;i<14;i++){float a=i*Mathf.PI/7,r=i%2==0?.5f:.22f;v.Add(new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-.04f));v.Add(new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,.04f));}
            for(int i=0;i<14;i++){int a=2+i*2,b=2+((i+1)%14)*2;t.AddRange(new[]{0,b,a,1,a+1,b+1,a,b,a+1,a+1,b,b+1});}
            return new Mesh{vertices=v.ToArray(),triangles=t.ToArray()};
        }

        static Mesh Plus()
        {
            var a=GameObject.CreatePrimitive(PrimitiveType.Cube);var b=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var combine=new[]{new CombineInstance{mesh=a.GetComponent<MeshFilter>().sharedMesh,transform=Matrix4x4.Scale(new Vector3(.22f,.65f,.18f))},new CombineInstance{mesh=b.GetComponent<MeshFilter>().sharedMesh,transform=Matrix4x4.Scale(new Vector3(.65f,.22f,.18f))}};
            var mesh=new Mesh();mesh.CombineMeshes(combine);UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);return mesh;
        }
    }
}
