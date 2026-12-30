using Unity.Netcode.Components;

namespace NoodleWar.UnityOnline
{
    public sealed class UgsOwnerTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
