using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Settings of the in-game light menu. Everything is generated when the avatar is built (Editor/Dimmer/Build),
    /// this component itself never reaches the uploaded avatar.
    /// </summary>
    [AddComponentMenu("Contrejour/Contrejour Light Menu")]
    [DisallowMultipleComponent]
    public sealed class ContrejourDimmer : MonoBehaviour
#if CJ_VRCSDK
        , VRC.SDKBase.IEditorOnly
#endif
    {
        [Serializable]
        public sealed class Control
        {
            public bool enabled;
            public float min;
            public float max;
            public float value;
            public bool saved = true;
            public bool synced = true;

            public Control()
            {
            }

            public Control(bool enabled, float min, float max, float value)
            {
                this.enabled = enabled;
                this.min = min;
                this.max = max;
                this.value = value;
            }
        }

        // Do not reorder, saved by index
        public enum MenuLanguage { Automatic, English, Chinese, Japanese }

        /// <summary>Language of the menu in the game. Automatic is the language of the editor that builds the avatar.</summary>
        public MenuLanguage menuLanguage = MenuLanguage.Automatic;

        /// <summary>Empty for a title in the menu's language</summary>
        public string menuName = "";
        public Texture2D menuIcon;

        // Do not reorder, saved by index
        public enum WorldAngle { FixedDirection, TurnWorldLight }

        public bool masterToggle = true;
        public bool masterDefault = true;
        public bool masterSaved = true;
        public bool masterSynced = true;

        public bool keepMaterialValues = true;
        public bool includeLilToon = true;
        public List<GameObject> excludes = new List<GameObject>();

        public Control minLight = new Control(true, 0f, 1f, 0.05f);
        public Control maxLight = new Control(true, 0f, 1f, 1f);
        public Control monochrome = new Control(false, 0f, 1f, 0f);
        public Control unlit = new Control(false, 0f, 1f, 0f);
        public Control saturation = new Control(false, 0f, 2f, 1f);
        public Control temperature = new Control(false, -1f, 1f, 0f);
        public Control emission = new Control(false, 0f, 2f, 1f);
        public Control lightYaw = new Control(false, -180f, 180f, 0f);
        public Control lightPitch = new Control(false, -90f, 90f, 0f);

        // Part of the menu as soon as one of the two angles is
        public Control lightSwitch = new Control(true, 0f, 1f, 0f);
        /// <summary>0: angles in the world, 1: angles seen from the player. Enabled means that it can be switched in the game.</summary>
        public Control lightFollow = new Control(true, 0f, 1f, 0f);
        public WorldAngle worldAngle = WorldAngle.FixedDirection;

        public Control backlight = new Control(false, 0f, 1f, 1f);
        public Control backlightAlways = new Control(false, 0f, 1f, 0f);
        /// <summary>Adds a light to the avatar that makes Unity create the depth texture. The value is whether it starts switched on.</summary>
        public Control backlightDepth = new Control(false, 0f, 1f, 1f);
        public Control backlightStrength = new Control(false, 0f, 3f, 1f);
    }
}
