using UnityEngine;

namespace ZenoniaProto
{
    // Keep the skin's LateUpdate after normal hero animation and restore before the next Update.
    [DefaultExecutionOrder(-1000)]
    public sealed class ClassicHeroRestore : MonoBehaviour
    {
        internal AstralKinDemo owner;
        void Update()
        {
            if (owner != null) owner.RestoreClassic();
        }
    }
}
