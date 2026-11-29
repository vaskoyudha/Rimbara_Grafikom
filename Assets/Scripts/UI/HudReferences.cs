using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    [Serializable]
    public sealed class HudReferences
    {
        public Canvas Canvas;
        public GameObject Gameplay;
        public GameObject Menu;
        public GameObject NameEntry;
        public GameObject ZoneSelect;
        public GameObject Settings;
        public GameObject Achievements;
        public GameObject Briefing;
        public GameObject Controls;
        public GameObject Pause;
        public GameObject Victory;
        public GameObject Dimmer;
        public GameObject SafeArea;
        public TMP_Text MissionNumber;
        public TMP_Text MissionTitle;
        public TMP_Text MissionDescription;
        public TMP_Text Seedlings;
        public TMP_Text Trees;
        public TMP_Text Fires;
        public TMP_Text Restoration;
        public TMP_Text Interaction;
        public TMP_Text Waypoint;
        public TMP_Text Toast;
        public TMP_Text VictoryResult;
        public TMP_Text BriefingTargets;
        public Image RestorationFill;
        public Image FireFill;
        public GameObject FireProgress;
        public RectTransform PlayerDot;
        public RectTransform TargetDot;
        public Button Start;
        public Button Continue;
        public Button NameConfirm;
        public Button NameBack;
        public TMP_InputField NameInput;
        public TMP_Text VolunteerName;
        public Button Begin;
        public Button ZoneABegin;
        public Button OpenControls;
        public Button OpenSettings;
        public Button OpenAchievements;
        public Button ControlsBack;
        public Button BriefingBack;
        public Button SettingsBack;
        public Button AchievementsBack;
        public Button ZoneSelectBack;
        public Button Resume;
        public Button PauseMenu;
        public Button Replay;
        public Button VictoryMenu;
        public Button[] Quit;
        public Slider Volume;
        public Slider Ambience;
        public Slider Sensitivity;
        public TMP_Text VolumeValue;
        public TMP_Text AmbienceValue;
        public TMP_Text SensitivityValue;
        public MenuScreensController MenuScreens;
        public TMP_Text WaypointDistance;
        public RectTransform DialoguePortraitFrame;
        public RectTransform DialogueDivider;
        public RectTransform CrosshairHorizontal;
        public RectTransform CrosshairVertical;
        public RectTransform EquipmentCard;
        public Button[] DialogueChoices;
    }
}
