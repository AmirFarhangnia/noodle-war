using UnityEngine;

namespace NoodleWar
{
    public enum NoodleFlavor { Spicy, Chicken, Beef, Mushroom, Squid }

    public static class NoodleFlavorVisuals
    {
        public static Color PacketColor(NoodleFlavor flavor)
        {
            switch (flavor)
            {
                case NoodleFlavor.Chicken: return new Color(1f, .72f, .08f);
                case NoodleFlavor.Beef: return new Color(.46f, .21f, .12f);
                case NoodleFlavor.Mushroom: return new Color(.24f, .72f, .30f);
                case NoodleFlavor.Squid: return new Color(.18f, .67f, .78f);
                default: return new Color(.95f, .12f, .07f);
            }
        }

        public static Color EffectColor(NoodleFlavor flavor)
        {
            switch (flavor)
            {
                case NoodleFlavor.Chicken: return new Color(1f, .83f, .20f);
                case NoodleFlavor.Beef: return new Color(.79f, .45f, .25f);
                case NoodleFlavor.Mushroom: return new Color(.36f, .90f, .44f);
                case NoodleFlavor.Squid: return new Color(.20f, .86f, .90f);
                default: return new Color(1f, .34f, .06f);
            }
        }
    }
}

