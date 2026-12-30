using UnityEngine;

namespace NoodleWar
{
    public static class NookoVfx
    {
        public static void Play(string effectName, Vector3 position)
        {
            NookoSfx.Play(effectName, position);
            var prefab = Resources.Load<GameObject>("NookoVFX/" + effectName);
            if (!prefab) return;
            var instance = Object.Instantiate(prefab, position, Quaternion.identity);
            instance.SetActive(true);
            foreach(var node in instance.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = 0;
            foreach(var particle in instance.GetComponentsInChildren<ParticleSystem>(true)) particle.Play(true);
            var effect = instance.GetComponent<Vfx3D.NativeComicEffect>();
            Object.Destroy(instance, effect ? Mathf.Max(.2f, effect.lifetime + .2f) : 2f);
        }

        public static void Impact(NoodleFlavor flavor, Vector3 point)
        {
            string name = flavor == NoodleFlavor.Spicy ? "Spicy blast" :
                flavor == NoodleFlavor.Beef ? "Beef heavy hit" :
                flavor == NoodleFlavor.Mushroom ? "Mushroom impact" :
                flavor == NoodleFlavor.Squid ? "Squid ink splash" : "Chicken surface hit";
            Play(name, point);
        }
    }
}


