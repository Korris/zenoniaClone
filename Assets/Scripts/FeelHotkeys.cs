using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>F12 toggles bloom (F6 = Archer switch since 01/12/2026), F toggles all combat effects, for A/B comparison with the web build.</summary>
    public class FeelHotkeys : MonoBehaviour
    {
        BloomEffect bloom;

        public void Init(BloomEffect bloomEffect)
        {
            bloom = bloomEffect;
            if (bloom != null) bloom.enabled = FeelConfig.BloomOn;
        }

        void Update()
        {
            MechanicV4IdleTest.Tick();                                           // Delete: Mechanic V4 R3 idle art (24/12/2026 test)
            InkOutlineTestKey.Tick();                                           // F12 / Shift+F12: new / old idle outline (24/12/2026 test)
            if (InputAdapter.Pressed(GameKey.Bloom) && ShiftKey.CtrlHeld())      // bloom on Ctrl+F12 while the outline test owns F12
            {
                FeelConfig.BloomOn = !FeelConfig.BloomOn;
                if (bloom != null) bloom.enabled = FeelConfig.BloomOn;
            }
            if (InputAdapter.Pressed(GameKey.Fx)) FeelConfig.FxOn = !FeelConfig.FxOn;
        }
    }
}
