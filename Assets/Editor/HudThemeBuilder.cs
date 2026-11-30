using System.Collections.Generic;
using Rimbara.Inventory;
using Rimbara.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    public static class HudThemeBuilder
    {
        private static readonly HashSet<string> PrimaryButtons = new HashSet<string>
        {
            "Start restoration", "Continue button", "Enter Arunika", "Zone A begin", "Resume mission", "Play again", "Help back", "Dialogue next",
            "Name confirm"
        };

        /// <summary>Buttons styled by ApplyCustomButtonStyle — skip them in the generic ApplyButton loop.</summary>
        private static readonly HashSet<string> CustomStyledButtons = new HashSet<string>
        {
            "Controls button", "Settings button", "Menu quit", "Achievements button", "Name back", "Dialogue choice 0", "Dialogue choice 1"
        };

        private static readonly HashSet<string> GoldText = new HashSet<string>
        {
            "Menu eyebrow", "Zone select eyebrow", "Settings eyebrow", "Help eyebrow", "Pause eyebrow", "Victory eyebrow",
            "Name entry eyebrow",
            "Pause settings header",
            "Mission number",
            "Briefing targets", "Menu scope", "Restoration percent",
            "Volunteer role", "Quick slot 0 key", "Quick slot 1 key", "Quick slot 2 key"
        };

        private static readonly HashSet<string> SuccessText = new HashSet<string>
        {
            "RIMBARA title", "Zone select title", "Settings title", "Mission title", "Briefing title", "Help title", "Pause title", "Victory title",
            "Name entry title",
            "Waypoint instruction", "Waypoint distance", "Volunteer name"
        };

        private static readonly HashSet<string> MutedText = new HashSet<string>
        {
            "Map title", "Volume label", "Sensitivity label", "Menu footer",
            "Help tip", "Game subtitle",
            "Quick slots label", "Quick slot 0 lock text", "Quick slot 1 lock text", "Quick slot 2 lock text"
        };

        private static readonly HashSet<string> CenteredText = new HashSet<string>
        {
            "Menu eyebrow", "Zone select eyebrow", "Settings eyebrow", "Help eyebrow", "Pause eyebrow", "Victory eyebrow",
            "Name entry eyebrow",
            "RIMBARA title", "Zone select title", "Settings title", "Help title", "Pause title", "Victory title",
            "Name entry title", "Name entry description",
            "Pause description", "Game subtitle", "Menu scope",
            "Quick slot 0 lock text", "Quick slot 1 lock text", "Quick slot 2 lock text"
        };

        private static readonly HashSet<string> TitleText = new HashSet<string>
        {
            "RIMBARA title", "Zone select title", "Settings title", "Briefing title", "Help title", "Pause title", "Victory title",
            "Name entry title"
        };

        public static void Apply(Canvas canvas, UiKit kit)
        {
            if (canvas == null || kit == null) return;

            IndonesianText.ApplyStaticLabels(canvas.transform);

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(HudLayout.ReferenceWidth, HudLayout.ReferenceHeight);
                scaler.matchWidthOrHeight = 0.5f;
            }

            EnsureSafeArea(canvas);
            EnsureCornerChrome(canvas, kit);
            EnsureEquipmentCard(canvas, kit);
            EnsurePauseContent(canvas, kit);

            foreach (UnityEngine.UI.Image image in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                HudSurfaceTag tag = image.GetComponent<HudSurfaceTag>();
                if (tag != null)
                {
                    ApplyPanel(image, kit, tag.surface);
                    continue;
                }
                if (image.name == "Next destination")
                {
                    image.sprite = null;
                    image.color = Color.clear;
                    image.raycastTarget = false;
                    continue;
                }
                if (image.name == "Restoration bar background")
                {
                    image.sprite = kit.BarFrame != null ? kit.BarFrame : kit.Inset;
                    image.type = UnityEngine.UI.Image.Type.Sliced;
                    image.color = Color.white;
                    image.raycastTarget = false;
                    continue;
                }
                if (image.name == "Volume background" || image.name == "Sensitivity background")
                {
                    image.sprite = kit.SliderTrack;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                }
                else if (image.name == "Volume handle" || image.name == "Sensitivity handle")
                {
                    image.sprite = kit.SliderHandle;
                    image.type = Image.Type.Simple;
                    image.color = Color.white;
                }
                else if (image.name == "Volume filled" || image.name == "Sensitivity filled")
                {
                    image.sprite = kit.SliderFill;
                    image.type = Image.Type.Filled;
                    image.fillMethod = Image.FillMethod.Horizontal;
                    image.color = Color.white;
                }
                else if (image.name == "Pause divider")
                {
                    image.sprite = kit.Divider != null ? kit.Divider : kit.Ribbon;
                    image.type = Image.Type.Simple;
                    image.color = new Color(0.86f, 0.68f, 0.28f, 0.92f);
                    image.raycastTarget = false;
                }
                else if (image.name == "Restoration bar fill")
                {
                    ApplyFill(image, kit, HudFill.Restoration);
                }
                else if (image.name == "Water contact fill")
                {
                    ApplyFill(image, kit, HudFill.Water);
                }
            }

            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (CustomStyledButtons.Contains(button.name)) continue;
                Image image = button.GetComponent<Image>();
                if (image != null) ApplyButton(button, image, kit, PrimaryButtons.Contains(button.name));
            }

            // The new-game action keeps the same gilded plate as the other primary
            // buttons (so border, hover and scale all match) but is tinted green.
            Transform startRestoration = FindNode(canvas.transform, "Start restoration");
            if (startRestoration != null && startRestoration.TryGetComponent(out Button startButton))
            {
                ApplyCustomButtonStyle(startButton, kit.ButtonPrimaryNormal, kit.ButtonPrimaryHover,
                    kit.ButtonPrimaryPressed, kit.Cream);
                if (startButton.TryGetComponent(out Image startImage))
                    startImage.color = HudTheme.StartButtonTint;
            }

            // The briefing back action uses the same gilded kit plate as the
            // primary action; its narrower width carries the hierarchy.
            Transform briefingBack = FindNode(canvas.transform, "Briefing back");
            if (briefingBack != null && briefingBack.TryGetComponent(out Button briefingBackButton))
            {
                ApplyCustomButtonStyle(briefingBackButton, kit.ButtonPrimaryNormal, kit.ButtonPrimaryHover,
                    kit.ButtonPrimaryPressed, kit.Cream);
            }

            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == "Nameplate text" || text.name.StartsWith("Choice ")
                    || text.name.StartsWith("Tactical ") || text.name == "Map M hint" || text.name == "North U text"
                    || text.name.StartsWith("Zone ") || text.name.StartsWith("Settings ") || text.name.StartsWith("Quality ")
                    || text.name.StartsWith("TargetCard ") || text.name == "Name input text" || text.name == "Name input placeholder")
                    continue;
                bool isButtonLabel = text.name.EndsWith(" label") && text.transform.parent != null
                    && text.transform.parent.GetComponent<Button>() != null;
                if (isButtonLabel)
                {
                    text.font = kit.HeadingFont;
                    text.fontStyle = FontStyles.SmallCaps;
                    text.color = kit.Cream;
                    continue;
                }

                bool heading = text.fontStyle.HasFlag(FontStyles.Bold) || text.fontSize >= 28f;
                text.font = heading ? kit.HeadingFont : kit.BodyFont;
                if (kit.SeparatorSprite != null) text.spriteAsset = kit.SeparatorSprite;
                if (GoldText.Contains(text.name)) text.color = kit.Gold;
                else if (SuccessText.Contains(text.name)) text.color = kit.Cream;
                else if (MutedText.Contains(text.name)) text.color = kit.Muted;
                else text.color = kit.Parchment;

                if (text.name == "Waypoint instruction" || text.name == "Waypoint distance")
                    HudTheme.ApplyReadableShadow(text, 0.25f);

                if (CenteredText.Contains(text.name))
                {
                    text.alignment = TextAlignmentOptions.Center;
                    RectTransform rect = text.rectTransform;
                    rect.anchorMin = new Vector2(0.5f, rect.anchorMin.y);
                    rect.anchorMax = new Vector2(0.5f, rect.anchorMax.y);
                    rect.pivot = new Vector2(0.5f, rect.pivot.y);
                    rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y);
                }

                if (TitleText.Contains(text.name) && kit.TitleMaterial != null)
                {
                    text.font = kit.HeadingFont;
                    text.fontSharedMaterial = kit.TitleMaterial;
                }
            }

            HudLayout.Apply(canvas);
            HudContentLayout.Apply(canvas);
            LayoutPause(canvas);
        }

        public static void ApplyPanel(Image image, UiKit kit, HudSurface surface)
        {
            image.sprite = surface switch
            {
                HudSurface.Parchment => kit.ParchmentPanel,
                HudSurface.Popup => kit.Popup,
                HudSurface.Tooltip => kit.Tooltip,
                HudSurface.Inset => kit.Inset,
                HudSurface.Card => kit.CardSurface != null ? kit.CardSurface : kit.Inset,
                _ => kit.Window
            };
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = surface == HudSurface.Card
                ? new Color(0.78f, 0.76f, 0.74f, 1f)
                : Color.white;
        }

        public static void ApplyButton(Button button, Image image, UiKit kit, bool primary)
        {
            image.sprite = primary ? kit.ButtonPrimaryNormal : kit.ButtonSecondaryNormal;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = primary ? kit.ButtonPrimaryHover : kit.ButtonSecondaryHover,
                pressedSprite = primary ? kit.ButtonPrimaryPressed : kit.ButtonSecondaryPressed,
                selectedSprite = primary ? kit.ButtonPrimaryHover : kit.ButtonSecondaryHover,
                disabledSprite = primary ? kit.ButtonPrimaryDisabled : kit.ButtonSecondaryDisabled
            };
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.font = kit.HeadingFont;
                label.fontStyle = FontStyles.SmallCaps;
                label.color = kit.Cream;
            }
            // Sprite swaps alone read weakly on the leather plate, so every themed
            // button also gets the shared scale feedback used by dialogue choices.
            if (button.GetComponent<ButtonHoverAnimation>() == null)
                button.gameObject.AddComponent<ButtonHoverAnimation>();
        }

        public static void ApplyFill(Image image, UiKit kit, HudFill fill)
        {
            image.sprite = fill == HudFill.Water ? kit.BarManaFill : kit.BarXpFill;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.color = Color.white;
        }

        private static void EnsureCornerChrome(Canvas canvas, UiKit kit)
        {
            Transform volunteer = FindNode(canvas.transform, "Volunteer card");
            if (volunteer != null)
            {
                Transform frame = volunteer.Find("Volunteer portrait frame");
                if (frame != null)
                {
                    var frameImage = frame.GetComponent<UnityEngine.UI.Image>();
                    if (frameImage != null)
                    {
                        frameImage.sprite = kit.CardInset != null ? kit.CardInset : kit.Inset;
                        frameImage.type = UnityEngine.UI.Image.Type.Sliced;
                        frameImage.color = Color.white;
                        frameImage.raycastTarget = false;
                    }
                }

                Transform portrait = frame != null ? frame.Find("Volunteer portrait") : volunteer.Find("Volunteer portrait");
                if (portrait != null)
                {
                    var portraitImage = portrait.GetComponent<UnityEngine.UI.Image>();
                    if (portraitImage != null)
                    {
                        portraitImage.sprite = kit.VolunteerPortrait;
                        portraitImage.type = UnityEngine.UI.Image.Type.Simple;
                        portraitImage.preserveAspect = false;
                        portraitImage.color = Color.white;
                        portraitImage.enabled = kit.VolunteerPortrait != null;
                        portraitImage.raycastTarget = false;
                    }
                }

                EnsureImageChild(volunteer, "Volunteer divider",
                    kit.Divider != null ? kit.Divider : kit.Ribbon,
                    UnityEngine.UI.Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), 0);
                EnsureImageChild(volunteer, "Volunteer role badge",
                    kit.RowInset != null ? kit.RowInset : kit.Inset,
                    UnityEngine.UI.Image.Type.Sliced, new Color(1f, 1f, 1f, 0.88f), 0);
                Transform role = volunteer.Find("Volunteer role");
                if (role != null) role.SetAsLastSibling();
            }

            Transform counters = FindNode(canvas.transform, "Restoration counters");
            if (counters != null)
            {
                for (int i = 0; i < 3; i++)
                    EnsureImageChild(counters, "Counter row " + i,
                        kit.RowInset != null ? kit.RowInset : kit.Inset,
                        UnityEngine.UI.Image.Type.Sliced, new Color(1f, 1f, 1f, 0.80f), 0);
                EnsureImageChild(counters, "Counter icon 0", kit.IconBag,
                    UnityEngine.UI.Image.Type.Simple, kit.Cream, counters.childCount - 1, true);
                EnsureImageChild(counters, "Counter icon 1", kit.IconRubble,
                    UnityEngine.UI.Image.Type.Simple, Color.white, counters.childCount - 1, true);
                EnsureImageChild(counters, "Counter icon 2", kit.IconFire,
                    UnityEngine.UI.Image.Type.Simple, Color.white, counters.childCount - 1, true);
                EnsureTopBorderBadge(counters, "Progress header badge", "Progress header label", "PROGRESS", 156f, kit);
            }

            Transform waypoint = FindNode(canvas.transform, "Next destination");
            if (waypoint != null)
            {
                EnsureTextChild(waypoint, "Waypoint distance", "0 M", kit, 16f, 1.0f, kit.Cream, FontStyles.Bold);
                Transform arrow = waypoint.Find("Waypoint 3D arrow");
                GameObject arrowGo = arrow != null ? arrow.gameObject
                    : new GameObject("Waypoint 3D arrow", typeof(RectTransform), typeof(UnityEngine.UI.RawImage), typeof(WaypointArrow3D));
                arrowGo.layer = 5;
                if (arrow == null) arrowGo.transform.SetParent(waypoint, false);
                if (arrowGo.GetComponent<WaypointArrow3D>() == null) arrowGo.AddComponent<WaypointArrow3D>();
                var raw = arrowGo.GetComponent<UnityEngine.UI.RawImage>();
                raw.raycastTarget = false;
            }

            Transform dialogue = FindNode(canvas.transform, "Coordinator dialogue");
            if (dialogue != null) EnsureDialogueChoices(dialogue, kit);

            EnsureCoordinatorNameplate(canvas, kit);
            EnsureMap(canvas, kit);
            EnsureMenuScreens(canvas, kit);
        }

        private static void EnsureMap(Canvas canvas, UiKit kit)
        {
            Transform map = FindNode(canvas.transform, "Arunika field map");
            Transform gameplay = FindNode(canvas.transform, "Gameplay HUD");
            if (map == null || kit.WorldMap == null) return;

            var toggleBtn = map.GetComponent<Button>() ?? map.gameObject.AddComponent<Button>();
            toggleBtn.transition = Selectable.Transition.None;
            toggleBtn.targetGraphic = map.GetComponent<Image>();

            Transform mapTitle = map.Find("Map title");
            if (mapTitle != null) mapTitle.gameObject.SetActive(false);

            Transform mapHint = map.Find("Map M hint");
            if (mapHint != null) mapHint.gameObject.SetActive(false);

            EnsureTopBorderBadge(map, "Map header badge", "Map header label", "MAP", 120f, kit);

            Transform coords = map.Find("Map coordinates");
            if (coords == null) return;
            if (coords.GetComponent<RectMask2D>() == null) coords.gameObject.AddComponent<RectMask2D>();

            string[] legacyNodes = { "Zone A", "Zone B", "Zone C", "Trail", "A label", "B label", "C label" };
            foreach (string legacy in legacyNodes)
            {
                Transform t = coords.Find(legacy);
                if (t != null) t.gameObject.SetActive(false);
            }

            // Solid dark ground backing behind rotated map corners
            Transform backdropT = EnsureRectImage(coords, "Radar map backdrop", null, new Color(0.08f, 0.06f, 0.045f, 1f), 0);
            StretchFull(backdropT as RectTransform);

            Transform mapImgT = EnsureRectImage(coords, "Radar topdown image", kit.WorldMap, Color.white, 1);
            var mapImg = mapImgT.GetComponent<Image>();
            mapImg.preserveAspect = false;

            Transform gpsT = EnsureRectImage(coords, "Radar GPS route", null, new Color(0.95f, 0.72f, 0.22f, 0.82f), 2);
            gpsT.gameObject.SetActive(false);

            Transform blipsT = EnsureEmptyRect(coords, "Radar secondary blips", 3);
            StretchFull(blipsT as RectTransform);

            Transform targetT = coords.Find("Destination dot");
            if (targetT == null) targetT = EnsureRectImage(coords, "Destination dot", kit.RadarBlipDiamond, new Color(0.95f, 0.72f, 0.22f, 1f), 4);
            targetT.SetSiblingIndex(4);
            var targetImg = targetT.GetComponent<Image>();
            if (kit.RadarBlipDiamond != null) targetImg.sprite = kit.RadarBlipDiamond;
            targetImg.color = new Color(0.95f, 0.72f, 0.22f, 1f);
            targetImg.raycastTarget = false;
            (targetT as RectTransform).sizeDelta = new Vector2(15f, 15f);

            Transform fovT = EnsureRectImage(coords, "Radar FOV cone", kit.RadarFov, Color.white, 5);
            var fovRect = fovT as RectTransform;
            fovRect.anchorMin = fovRect.anchorMax = new Vector2(0.5f, 0.5f);
            fovRect.pivot = new Vector2(0.5f, 0f);
            fovRect.anchoredPosition = Vector2.zero;
            fovRect.sizeDelta = new Vector2(88f, 88f);

            Transform playerT = coords.Find("Volunteer dot");
            if (playerT == null) playerT = EnsureRectImage(coords, "Volunteer dot", kit.RadarChevron, Color.white, 6);
            playerT.SetSiblingIndex(6);
            var playerImg = playerT.GetComponent<Image>();
            if (kit.RadarChevron != null) playerImg.sprite = kit.RadarChevron;
            playerImg.color = Color.white;
            playerImg.raycastTarget = false;
            (playerT as RectTransform).sizeDelta = new Vector2(18f, 18f);

            Transform bezelT = EnsureRectImage(coords, "Radar bezel frame", kit.RadarBezel, Color.white, 7);
            StretchFull(bezelT as RectTransform);
            var bezelImg = bezelT.GetComponent<Image>();
            bezelImg.type = Image.Type.Sliced;

            Transform northT = EnsureRectImage(coords, "Radar north badge", kit.RadarBlipDot, new Color(0.11f, 0.08f, 0.05f, 0.96f), 8);
            var northRect = northT as RectTransform;
            northRect.anchorMin = northRect.anchorMax = new Vector2(0.5f, 0.5f);
            northRect.pivot = new Vector2(0.5f, 0.5f);
            northRect.sizeDelta = new Vector2(18f, 18f);
            EnsureTextChild(northT, "North U text", "U", kit, 10f, 0f, kit.Gold, FontStyles.Bold);
            var northLabel = northT.Find("North U text") as RectTransform;
            if (northLabel != null)
            {
                StretchFull(northLabel);
                northLabel.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            }

            var controller = map.GetComponent<MapController>() ?? map.gameObject.AddComponent<MapController>();
            controller.ConfigureMinimap(
                kit.WorldMin, kit.WorldSize, kit.RadarBlipDot,
                coords as RectTransform, mapImgT as RectTransform,
                playerT as RectTransform, fovRect,
                targetT as RectTransform, gpsT as RectTransform,
                northRect, blipsT as RectTransform);

            if (gameplay == null) return;
            Transform overlayT = gameplay.Find("Arunika tactical map");
            GameObject overlayGo = overlayT != null ? overlayT.gameObject
                : new GameObject("Arunika tactical map", typeof(RectTransform), typeof(Image));
            overlayGo.layer = 5;
            if (overlayT == null) overlayGo.transform.SetParent(gameplay, false);
            var overlayBg = overlayGo.GetComponent<Image>();
            ApplyPanel(overlayBg, kit, HudSurface.Window);
            overlayBg.raycastTarget = true;

            EnsureTextChild(overlayGo.transform, "Tactical map title", "PETA TAKTIS ARUNIKA", kit, 22f, 2.2f, kit.Gold, FontStyles.Bold);
            var titleRect = overlayGo.transform.Find("Tactical map title") as RectTransform;
            if (titleRect != null)
            {
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.anchoredPosition = new Vector2(0f, -22f);
                titleRect.sizeDelta = new Vector2(-60f, 30f);
                titleRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            }

            EnsureImageChild(overlayGo.transform, "Tactical map divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), 1);
            var divRect = overlayGo.transform.Find("Tactical map divider") as RectTransform;
            if (divRect != null)
            {
                divRect.anchorMin = new Vector2(0f, 1f);
                divRect.anchorMax = new Vector2(1f, 1f);
                divRect.pivot = new Vector2(0.5f, 1f);
                divRect.anchoredPosition = new Vector2(0f, -54f);
                divRect.sizeDelta = new Vector2(-80f, 10f);
            }

            Transform surfaceT = EnsureEmptyRect(overlayGo.transform, "Tactical map surface", 2);
            var surfaceRect = surfaceT as RectTransform;
            surfaceRect.anchorMin = surfaceRect.anchorMax = new Vector2(0.5f, 0.5f);
            surfaceRect.pivot = new Vector2(0.5f, 0.5f);
            surfaceRect.anchoredPosition = new Vector2(0f, -4f);
            surfaceRect.sizeDelta = new Vector2(560f, 560f);
            if (surfaceT.GetComponent<RectMask2D>() == null) surfaceT.gameObject.AddComponent<RectMask2D>();

            Transform fullImgT = EnsureRectImage(surfaceT, "Tactical topdown image", kit.WorldMap, Color.white, 0);
            StretchFull(fullImgT as RectTransform);

            Transform fullGpsT = EnsureRectImage(surfaceT, "Tactical GPS route", null, new Color(0.95f, 0.72f, 0.22f, 0.85f), 1);
            fullGpsT.gameObject.SetActive(false);

            Transform fullBlipsT = EnsureEmptyRect(surfaceT, "Tactical secondary blips", 2);
            StretchFull(fullBlipsT as RectTransform);

            Transform fullTargetT = EnsureRectImage(surfaceT, "Tactical target dot", kit.RadarBlipDiamond, new Color(0.95f, 0.72f, 0.22f, 1f), 3);
            (fullTargetT as RectTransform).sizeDelta = new Vector2(20f, 20f);

            Transform fullFovT = EnsureRectImage(surfaceT, "Tactical FOV cone", kit.RadarFov, Color.white, 4);
            var fullFovRect = fullFovT as RectTransform;
            fullFovRect.anchorMin = fullFovRect.anchorMax = new Vector2(0.5f, 0.5f);
            fullFovRect.pivot = new Vector2(0.5f, 0f);
            fullFovRect.sizeDelta = new Vector2(96f, 96f);

            Transform fullPlayerT = EnsureRectImage(surfaceT, "Tactical player chevron", kit.RadarChevron, Color.white, 5);
            (fullPlayerT as RectTransform).sizeDelta = new Vector2(22f, 22f);

            Transform fullBezelT = EnsureRectImage(surfaceT, "Tactical bezel frame", kit.RadarBezel, Color.white, 6);
            StretchFull(fullBezelT as RectTransform);
            fullBezelT.GetComponent<Image>().type = Image.Type.Sliced;

            EnsureTextChild(overlayGo.transform, "Tactical map legend",
                "<color=#FFF4D2>▲</color> Relawan   <color=#F2B838><sprite name=\"diamond\" tint=1></color> Tujuan   <color=#EB5738>●</color> Api   <color=#7AC75C>●</color> Tugas   <color=#8CD6F2>●</color> NPC   |   [M] Tutup",
                kit, 13.5f, 0.4f, kit.Cream, FontStyles.Normal);
            var legendRect = overlayGo.transform.Find("Tactical map legend") as RectTransform;
            if (legendRect != null)
            {
                legendRect.anchorMin = new Vector2(0f, 0f);
                legendRect.anchorMax = new Vector2(1f, 0f);
                legendRect.pivot = new Vector2(0.5f, 0f);
                legendRect.anchoredPosition = new Vector2(0f, 26f);
                legendRect.sizeDelta = new Vector2(-60f, 24f);
                var lTxt = legendRect.GetComponent<TMP_Text>();
                if (kit.SeparatorSprite != null) lTxt.spriteAsset = kit.SeparatorSprite;
                lTxt.richText = true;
                lTxt.alignment = TextAlignmentOptions.Center;
            }

            overlayGo.SetActive(false);
            controller.ConfigureExpandedMap(
                overlayGo, surfaceRect,
                fullPlayerT as RectTransform, fullFovRect,
                fullTargetT as RectTransform, fullGpsT as RectTransform,
                fullBlipsT as RectTransform);
        }

        private static void EnsureEquipmentCard(Canvas canvas, UiKit kit)
        {
            Transform equipment = FindNode(canvas.transform, "Equipment card");
            if (equipment == null) return;

            Transform oldLabel = equipment.Find("Quick slots label");
            if (oldLabel != null) oldLabel.gameObject.SetActive(false);

            for (int i = 0; i < QuickSlotBar.Catalog.Count; i++)
            {
                string slotName = "Quick slot " + i;
                Transform slot = equipment.Find(slotName);
                if (slot == null) continue;

                if (slot.GetComponent<UnityEngine.UI.Image>() is UnityEngine.UI.Image slotImage)
                {
                    slotImage.sprite = kit.CardInset != null ? kit.CardInset : kit.Inset;
                    slotImage.type = UnityEngine.UI.Image.Type.Sliced;
                    slotImage.color = Color.white;
                    slotImage.raycastTarget = false;
                }

                Transform selected = EnsureImageChild(slot, slotName + " selected", kit.SlotSelected,
                    UnityEngine.UI.Image.Type.Sliced, new Color(0.88f, 0.96f, 0.78f, 0.92f), 0);
                if (selected != null) selected.gameObject.SetActive(false);

                Sprite icon = i == 0 ? kit.IconHand : i == 1 ? kit.IconWater : kit.IconSeedling;
                Transform iconT = EnsureImageChild(slot, slotName + " icon", icon,
                    UnityEngine.UI.Image.Type.Simple, kit.Cream, 1, true);
                if (iconT != null && iconT.GetComponent<UnityEngine.UI.Image>() is UnityEngine.UI.Image iconImage)
                    iconImage.preserveAspect = true;

                EnsureImageChild(slot, slotName + " key badge",
                    kit.RowInset != null ? kit.RowInset : kit.SlotLocked,
                    UnityEngine.UI.Image.Type.Sliced, new Color(0.14f, 0.09f, 0.06f, 0.96f), 2);
                EnsureTextChild(slot, slotName + " key", (i + 1).ToString(), kit, 10.5f, 0f, kit.Gold, FontStyles.Bold);
                Transform keyText = slot.Find(slotName + " key");
                if (keyText != null && keyText.GetComponent<TMP_Text>() is TMP_Text keyLabel)
                {
                    keyLabel.alignment = TextAlignmentOptions.Center;
                    keyLabel.transform.SetAsLastSibling();
                }

                Transform lockT = EnsureImageChild(slot, slotName + " lock",
                    kit.RowInset != null ? kit.RowInset : kit.SlotLocked,
                    UnityEngine.UI.Image.Type.Sliced, new Color(0.08f, 0.05f, 0.04f, 0.88f), slot.childCount - 1);
                if (lockT != null)
                {
                    EnsureTextChild(lockT, slotName + " lock text", "TERKUNCI", kit, 8.5f, 0.4f, kit.Muted, FontStyles.Bold);
                    Transform lockText = lockT.Find(slotName + " lock text");
                    if (lockText != null && lockText.GetComponent<TMP_Text>() is TMP_Text lockLabel)
                        lockLabel.alignment = TextAlignmentOptions.Center;
                }
            }

            EnsureTopBorderBadge(equipment, "Equipment header badge", "Equipment header label",
                IndonesianText.Labels["Quick slots label"], 152f, kit, 24f, 11f);
        }

        private static void EnsurePauseContent(Canvas canvas, UiKit kit)
        {
            RectTransform card = FindNode(canvas.transform, "Pause card") as RectTransform;
            if (card == null) return;

            // A plate that straddles the top border, matching the field-map header.
            Transform header = card.Find("Pause header badge");
            if (header == null)
            {
                var go = new GameObject("Pause header badge", typeof(RectTransform), typeof(Image));
                go.layer = 5;
                go.transform.SetParent(card, false);
                header = go.transform;
            }
            var headerImage = header.GetComponent<Image>();
            headerImage.sprite = kit.CardInset != null ? kit.CardInset : (kit.Tooltip != null ? kit.Tooltip : kit.Window);
            headerImage.type = Image.Type.Sliced;
            headerImage.color = Color.white;
            headerImage.raycastTarget = false;

            Transform eyebrow = card.Find("Pause eyebrow");
            if (eyebrow != null && eyebrow.parent != header)
                eyebrow.SetParent(header, false);

            EnsureTextChild(card, "Pause settings header", IndonesianText.Labels["Pause settings header"], kit, 12f, 2f, kit.Gold, FontStyles.Bold);
            EnsureTextChild(card, "Volume value", "100%", kit, 13f, 0.8f, kit.Cream, FontStyles.Bold);
            EnsureTextChild(card, "Ambience label", IndonesianText.Labels["Ambience label"], kit, 12f, 1.5f, kit.Muted, FontStyles.Bold);
            EnsureTextChild(card, "Ambience value", "100%", kit, 13f, 0.8f, kit.Cream, FontStyles.Bold);
            EnsureTextChild(card, "Sensitivity label", IndonesianText.Labels["Sensitivity label"], kit, 12f, 1.5f, kit.Muted, FontStyles.Bold);
            EnsureTextChild(card, "Sensitivity value", "100%", kit, 13f, 0.8f, kit.Cream, FontStyles.Bold);
            EnsureImageChild(card, "Pause divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), card.childCount);

            // Clone the volume slider so the new row keeps the same wiring and look.
            if (card.Find("Sensitivity slider") == null)
            {
                Transform volume = card.Find("Volume slider");
                if (volume != null)
                {
                    GameObject clone = Object.Instantiate(volume.gameObject, card);
                    clone.name = "Sensitivity slider";
                    RenameSliderParts(clone.transform, "Volume ", "Sensitivity ");
                    var slider = clone.GetComponent<Slider>();
                    if (slider != null)
                    {
                        slider.minValue = 0.25f;
                        slider.maxValue = 2f;
                        slider.value = 1f;
                        slider.SetValueWithoutNotify(1f);
                    }
                }
            }

            if (card.Find("Ambience slider") == null)
            {
                Transform volume = card.Find("Volume slider");
                if (volume != null)
                {
                    GameObject clone = Object.Instantiate(volume.gameObject, card);
                    clone.name = "Ambience slider";
                    RenameSliderParts(clone.transform, "Volume ", "Ambience ");
                    var slider = clone.GetComponent<Slider>();
                    if (slider != null)
                    {
                        slider.minValue = 0f;
                        slider.maxValue = 1f;
                        slider.value = 1f;
                        slider.SetValueWithoutNotify(1f);
                    }
                }
            }

            // Secondary hover keeps the leather plate; scale feedback replaces the
            // old wood sprite swap so a hovered button no longer looks outdated.
            foreach (string buttonName in new[] { "Resume mission", "Pause return menu", "Pause quit" })
            {
                Transform button = card.Find(buttonName);
                if (button != null && button.GetComponent<ButtonHoverAnimation>() == null)
                    button.gameObject.AddComponent<ButtonHoverAnimation>();
            }

            header.SetAsLastSibling();
        }

        private static void RenameSliderParts(Transform slider, string from, string to)
        {
            foreach (Transform part in slider.GetComponentsInChildren<Transform>(true))
                if (part.name.StartsWith(from, System.StringComparison.Ordinal))
                    part.name = to + part.name.Substring(from.Length);
        }

        private static void LayoutPause(Canvas canvas)
        {
            RectTransform card = FindNode(canvas.transform, "Pause card") as RectTransform;
            if (card == null) return;

            const float content = 434f;
            float left = (card.rect.width - content) * 0.5f;
            card.sizeDelta = new Vector2(540f, 604f);

            Transform header = card.Find("Pause header badge");
            if (header is RectTransform headerRect)
            {
                headerRect.anchorMin = headerRect.anchorMax = new Vector2(0.5f, 1f);
                headerRect.pivot = new Vector2(0.5f, 0.5f);
                headerRect.anchoredPosition = Vector2.zero;
                headerRect.sizeDelta = new Vector2(320f, 46f);

                if (header.Find("Pause eyebrow") is RectTransform eyebrow)
                {
                    eyebrow.anchorMin = Vector2.zero;
                    eyebrow.anchorMax = Vector2.one;
                    eyebrow.pivot = new Vector2(0.5f, 0.5f);
                    eyebrow.offsetMin = new Vector2(10f, 2f);
                    eyebrow.offsetMax = new Vector2(-10f, -2f);
                    if (eyebrow.GetComponent<TMP_Text>() is TMP_Text label)
                    {
                        label.alignment = TextAlignmentOptions.Center;
                        label.enableAutoSizing = true;
                        label.fontSizeMin = 20f;
                        label.fontSizeMax = 28f;
                        label.fontSize = 28f;
                    }
                }
            }

            PlacePauseChild(card, "Pause title", left, -54f, content, 54f);
            PlacePauseChild(card, "Pause description", left, -116f, content, 38f);
            PlacePauseChild(card, "Pause divider", left, -166f, content, 10f);
            PlacePauseChild(card, "Pause settings header", left, -188f, content, 18f);
            PlacePauseChild(card, "Volume label", left, -216f, 300f, 20f);
            PlacePauseChild(card, "Volume value", left + content - 120f, -216f, 120f, 20f);
            PlacePauseChild(card, "Volume slider", left, -244f, content, 24f);
            PlacePauseChild(card, "Ambience label", left, -282f, 300f, 20f);
            PlacePauseChild(card, "Ambience value", left + content - 120f, -282f, 120f, 20f);
            PlacePauseChild(card, "Ambience slider", left, -310f, content, 24f);
            PlacePauseChild(card, "Sensitivity label", left, -348f, 300f, 20f);
            PlacePauseChild(card, "Sensitivity value", left + content - 120f, -348f, 120f, 20f);
            PlacePauseChild(card, "Sensitivity slider", left, -376f, content, 24f);
            PlacePauseChild(card, "Resume mission", left, -418f, content, 54f);
            PlacePauseChild(card, "Pause return menu", left, -490f, 266f, 50f);
            PlacePauseChild(card, "Pause quit", left + content - 150f, -490f, 150f, 50f);

            AlignPauseValue(card, "Volume value");
            AlignPauseValue(card, "Ambience value");
            AlignPauseValue(card, "Sensitivity value");
        }

        private static void PlacePauseChild(RectTransform card, string name, float x, float top, float width, float height)
        {
            if (!(card.Find(name) is RectTransform child)) return;
            child.anchorMin = child.anchorMax = new Vector2(0f, 1f);
            child.pivot = new Vector2(0f, 1f);
            child.sizeDelta = new Vector2(width, height);
            child.anchoredPosition = new Vector2(x, top);
        }

        private static void AlignPauseValue(RectTransform card, string name)
        {
            if (card.Find(name)?.GetComponent<TMP_Text>() is TMP_Text label)
                label.alignment = TextAlignmentOptions.Right;
        }

        private static void EnsureTopBorderBadge(Transform parent, string badgeName, string labelName, string copy, float width, UiKit kit, float height = 36f, float fontSize = 18f)
        {
            if (parent == null) return;
            Transform badgeT = EnsureRectImage(
                parent,
                badgeName,
                kit.CardInset != null ? kit.CardInset : (kit.Tooltip != null ? kit.Tooltip : kit.Window),
                Color.white,
                parent.childCount - 1);
            var badgeImg = badgeT.GetComponent<Image>();
            badgeImg.type = Image.Type.Sliced;
            badgeImg.raycastTarget = false;
            var badgeRect = badgeT as RectTransform;
            badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0.5f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = Vector2.zero;
            badgeRect.sizeDelta = new Vector2(width, height);

            EnsureTextChild(badgeT, labelName, copy, kit, fontSize, 2.0f, kit.Cream, FontStyles.Bold);
            var badgeLabel = badgeT.Find(labelName)?.GetComponent<TMP_Text>();
            if (badgeLabel != null)
            {
                badgeLabel.alignment = TextAlignmentOptions.Center;
                badgeLabel.raycastTarget = false;
                StretchFull(badgeLabel.rectTransform);
                HudTheme.ApplyReadableShadow(badgeLabel, 0.2f);
            }
            badgeT.SetAsLastSibling();
        }

        private static Transform EnsureRectImage(Transform parent, string name, Sprite sprite, Color color, int sibling)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(Mathf.Clamp(sibling, 0, parent.childCount - 1));
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go.transform;
        }

        private static Transform EnsureEmptyRect(Transform parent, string name, int sibling)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(Mathf.Clamp(sibling, 0, parent.childCount - 1));
            return go.transform;
        }

        private static void StretchFull(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureCoordinatorNameplate(Canvas canvas, UiKit kit)
        {
            Transform gameplay = FindNode(canvas.transform, "Gameplay HUD");
            var coordinator = Object.FindFirstObjectByType<Rimbara.Interaction.CoordinatorDialogue>(FindObjectsInactive.Include);
            if (gameplay == null || coordinator == null) return;

            Transform existing = gameplay.Find("Coordinator nameplate 2D");
            GameObject go = existing != null ? existing.gameObject
                : new GameObject("Coordinator nameplate 2D", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup), typeof(NpcNameplate2D));
            go.layer = 5;
            if (existing == null) go.transform.SetParent(gameplay, false);
            go.transform.SetAsFirstSibling();

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(204f, 46f);

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            ApplyPanel(bg, kit, HudSurface.Inset);
            bg.color = new Color(1f, 1f, 1f, 0.94f);
            bg.raycastTarget = false;

            Transform iconT = go.transform.Find("Nameplate icon");
            GameObject iconGo = iconT != null ? iconT.gameObject : new GameObject("Nameplate icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.layer = 5;
            if (iconT == null) iconGo.transform.SetParent(go.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(12f, 0f);
            iconRect.sizeDelta = new Vector2(20f, 20f);
            var iconImg = iconGo.GetComponent<UnityEngine.UI.Image>();
            iconImg.sprite = kit.IconQuest != null ? kit.IconQuest : kit.IconCompass;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            Transform textT = go.transform.Find("Nameplate text");
            GameObject textGo = textT != null ? textT.gameObject : new GameObject("Nameplate text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.layer = 5;
            if (textT == null) textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(38f, 4f);
            textRect.offsetMax = new Vector2(-10f, -4f);

            var label = textGo.GetComponent<TMP_Text>();
            label.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
            label.fontStyle = FontStyles.Normal;
            label.enableAutoSizing = false;
            label.fontSize = 11.5f;
            label.lineSpacing = -6f;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.richText = true;
            label.color = kit.Cream;
            label.raycastTarget = false;
            label.text = "<b><size=13><color=#C99A3F>" + DialogueCopy.CoordinatorName + "</color></size></b>\n<size=10.5><color=#FFF0CC>" + DialogueCopy.CoordinatorSpeaker + "</color></size>";
            HudTheme.ApplyReadableShadow(label, 0.16f);

            Transform beacon = coordinator.transform.Find("Beacon - MISSION COORDINATOR");
            var nameplate = go.GetComponent<NpcNameplate2D>() ?? go.AddComponent<NpcNameplate2D>();
            nameplate.Configure(coordinator.transform, beacon != null ? beacon.gameObject : null);
        }

        private static void EnsureDialogueChoices(Transform dialogue, UiKit kit)
        {
            EnsureImageChild(dialogue, "Dialogue divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                UnityEngine.UI.Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), dialogue.childCount - 1);
            Transform nextTransform = dialogue.Find("Dialogue next");
            if (nextTransform != null) nextTransform.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++)
            {
                string choiceName = "Dialogue choice " + i;
                Transform existing = dialogue.Find(choiceName);
                GameObject go;
                if (existing != null)
                {
                    go = existing.gameObject;
                }
                else if (nextTransform != null)
                {
                    go = Object.Instantiate(nextTransform.gameObject, dialogue);
                    go.name = choiceName;
                }
                else
                {
                    go = new GameObject(choiceName, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                    go.layer = 5;
                    go.transform.SetParent(dialogue, false);
                    var lbl = new GameObject("Choice label", typeof(RectTransform), typeof(TextMeshProUGUI));
                    lbl.layer = 5;
                    lbl.transform.SetParent(go.transform, false);
                }

                var btn = go.GetComponent<UnityEngine.UI.Button>();
                var img = go.GetComponent<UnityEngine.UI.Image>();
                btn.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                if (i == 0)
                {
                    ApplyButton(btn, img, kit, true);
                }
                else
                {
                    ApplyCustomButtonStyle(
                        btn,
                        kit.ButtonAccentNormal != null ? kit.ButtonAccentNormal : kit.ButtonPrimaryNormal,
                        kit.ButtonAccentNormal != null ? kit.ButtonAccentNormal : kit.ButtonPrimaryNormal,
                        kit.ButtonAccentPressed != null ? kit.ButtonAccentPressed : kit.ButtonPrimaryPressed,
                        kit.Cream);
                }
                if (go.GetComponent<ButtonHoverAnimation>() == null)
                    go.AddComponent<ButtonHoverAnimation>();

                var label = go.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.name = "Choice " + i + " text";
                    label.font = kit.HeadingFont != null ? kit.HeadingFont : kit.BodyFont;
                    label.fontStyle = FontStyles.SmallCaps;
                    label.color = kit.Cream;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 11f;
                    label.fontSizeMax = 14.5f;
                    label.alignment = TextAlignmentOptions.Center;
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = new Vector2(10f, 4f);
                    label.rectTransform.offsetMax = new Vector2(-10f, -4f);
                }
            }
        }

        private static Transform EnsureImageChild(Transform parent, string name, Sprite sprite, UnityEngine.UI.Image.Type type, Color color, int siblingIndex, bool preserveAspect = false)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.GetComponent<UnityEngine.UI.Image>() == null)
            {
                if (Application.isPlaying) Object.Destroy(existing.gameObject);
                else Object.DestroyImmediate(existing.gameObject);
                existing = null;
            }
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.layer = 5;
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.type = type;
            image.preserveAspect = preserveAspect;
            image.color = color;
            image.enabled = sprite != null;
            image.raycastTarget = false;
            return go.transform;
        }

        private static void EnsureTextChild(Transform parent, string name, string copy, UiKit kit, float fontSize, float spacing, Color? color = null, FontStyles style = FontStyles.Normal)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = 5;
            if (existing == null) go.transform.SetParent(parent, false);
            var text = go.GetComponent<TMP_Text>();
            text.text = copy;
            text.font = kit.HeadingFont != null ? kit.HeadingFont : kit.BodyFont;
            if (kit.SeparatorSprite != null) text.spriteAsset = kit.SeparatorSprite;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.characterSpacing = spacing;
            text.color = color ?? kit.Gold;
            text.raycastTarget = false;
        }

        private static Transform FindNode(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void EnsureMenuScreens(Canvas canvas, UiKit kit)
        {
            Transform safe = canvas.transform.Find("Safe area") ?? canvas.transform;
            Transform mainMenuCard = FindNode(canvas.transform, "Main menu card");
            Button settingsOpenBtn = null;
            Button achievementsOpenBtn = null;
            Button continueBtn = null;
            Button startMenuBtn = null;
            if (mainMenuCard != null)
            {
                var eyebrow = mainMenuCard.Find("Menu eyebrow");
                if (eyebrow != null) eyebrow.gameObject.SetActive(false);

                var rimbaraTitle = mainMenuCard.Find("RIMBARA title") as RectTransform;
                Transform oldInnerLogo = mainMenuCard.Find("RIMBARA logo card");
                if (oldInnerLogo != null) oldInnerLogo.gameObject.SetActive(false);

                Transform menuScreen = mainMenuCard.parent;
                if (kit.GameLogo != null && menuScreen != null)
                {
                    if (rimbaraTitle != null) rimbaraTitle.gameObject.SetActive(false);
                    EnsureImageChild(menuScreen, "RIMBARA logo", kit.GameLogo, Image.Type.Simple, Color.white, menuScreen.childCount);
                    var logoRect = menuScreen.Find("RIMBARA logo") as RectTransform;
                    if (logoRect != null)
                    {
                        logoRect.gameObject.SetActive(true);
                        var logoImg = logoRect.GetComponent<Image>();
                        if (logoImg != null) logoImg.preserveAspect = true;
                        logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 0.5f);
                        logoRect.pivot = new Vector2(0.5f, 0f);
                        logoRect.anchoredPosition = new Vector2(0f, 166f);
                        logoRect.sizeDelta = new Vector2(640f, 214f);
                        logoRect.SetAsLastSibling();
                    }
                }
                else
                {
                    var oldLogo = menuScreen != null ? menuScreen.Find("RIMBARA logo") : null;
                    if (oldLogo != null) oldLogo.gameObject.SetActive(false);
                    if (rimbaraTitle != null)
                    {
                        rimbaraTitle.gameObject.SetActive(true);
                        PositionTopCenter(rimbaraTitle, new Vector2(594f, 99f), -46f);
                    }
                }

                var gameSubtitle = mainMenuCard.Find("Game subtitle") as RectTransform;
                if (gameSubtitle != null)
                    PositionTopCenter(gameSubtitle, new Vector2(584f, 28f), -24f);

                // Ornate divider & story inset to match the HUD's fantasy craft
                EnsureImageChild(mainMenuCard, "Menu divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                    Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), 3);
                PositionTopCenter(mainMenuCard.Find("Menu divider") as RectTransform, new Vector2(604f, 10f), -58f);

                EnsureImageChild(mainMenuCard, "Menu story inset", kit.CardInset != null ? kit.CardInset : kit.Tooltip,
                    Image.Type.Sliced, new Color(1f, 1f, 1f, 0.92f), 4);
                PositionTopCenter(mainMenuCard.Find("Menu story inset") as RectTransform, new Vector2(604f, 130f), -76f);

                Transform scopeInset = mainMenuCard.Find("Menu scope inset");
                if (scopeInset != null) scopeInset.gameObject.SetActive(false);

                var story = mainMenuCard.Find("Menu story") as RectTransform;
                if (story != null)
                {
                    story.SetAsLastSibling();
                    PositionTopCenter(story, new Vector2(564f, 110f), -86f);
                    var storyText = story.GetComponent<TMP_Text>();
                    if (storyText != null)
                    {
                        storyText.enableAutoSizing = true;
                        storyText.fontSizeMin = 13f;
                        storyText.fontSizeMax = 17f;
                        storyText.fontSize = 17f;
                        storyText.alignment = TextAlignmentOptions.Center;
                    }
                }

                var scope = mainMenuCard.Find("Menu scope") as RectTransform;
                if (scope != null)
                    scope.gameObject.SetActive(false);

                var startBtn = mainMenuCard.Find("Start restoration") as RectTransform;
                if (startBtn != null)
                {
                    PositionTopLeft(startBtn, 58f, -222f, 604f, 58f);
                    FixButtonLabel(startBtn, 18f);
                    startMenuBtn = startBtn.GetComponent<Button>();
                }

                continueBtn = EnsureStyledButton(mainMenuCard, "Continue button",
                    IndonesianText.Labels["Continue button label"], kit, true);
                var continueRect = continueBtn.GetComponent<RectTransform>();
                PositionTopLeft(continueRect, 58f, -222f, 374f, 58f);
                FixButtonLabel(continueRect, 18f);
                continueBtn.gameObject.SetActive(false);

                var controlsBtn = mainMenuCard.Find("Controls button") as RectTransform;
                var quitBtn = mainMenuCard.Find("Menu quit") as RectTransform;
                achievementsOpenBtn = EnsureStyledButton(mainMenuCard, "Achievements button",
                    IndonesianText.Labels["Achievements button label"], kit, false);
                ApplyCustomButtonStyle(
                    achievementsOpenBtn,
                    kit.ButtonAccentNormal != null ? kit.ButtonAccentNormal : kit.ButtonPrimaryNormal,
                    kit.ButtonAccentNormal != null ? kit.ButtonAccentNormal : kit.ButtonPrimaryNormal,
                    kit.ButtonAccentPressed != null ? kit.ButtonAccentPressed : kit.ButtonPrimaryPressed,
                    kit.Cream);
                var achievementsRect = achievementsOpenBtn.GetComponent<RectTransform>();
                PositionTopLeft(achievementsRect, 58f, -292f, 604f, 50f);
                FixButtonLabel(achievementsRect, 16f);

                settingsOpenBtn = EnsureStyledButton(mainMenuCard, "Settings button",
                    IndonesianText.Labels["Settings button label"], kit, false);
                var settingsRect = settingsOpenBtn.GetComponent<RectTransform>();

                Sprite cardNormal = kit.CardInset != null ? kit.CardInset : kit.Tooltip;
                Sprite cardHover = kit.Tooltip != null ? kit.Tooltip : cardNormal;
                Sprite cardPressed = kit.Inset != null ? kit.Inset : cardNormal;

                if (controlsBtn != null)
                {
                    PositionTopLeft(controlsBtn, 58f, -356f, 192f, 46f);
                    ApplyCustomButtonStyle(controlsBtn.GetComponent<Button>(), cardNormal, cardHover, cardPressed, kit.Parchment);
                    FixButtonLabel(controlsBtn, 14f);
                }
                PositionTopLeft(settingsRect, 264f, -356f, 192f, 46f);
                ApplyCustomButtonStyle(settingsOpenBtn, cardNormal, cardHover, cardPressed, kit.Parchment);
                FixButtonLabel(settingsRect, 14f);
                if (quitBtn != null)
                {
                    PositionTopLeft(quitBtn, 470f, -356f, 192f, 46f);
                    ApplyCustomButtonStyle(quitBtn.GetComponent<Button>(), cardNormal, cardHover, cardPressed, kit.Parchment);
                    FixButtonLabel(quitBtn, 14f);
                }

                var footer = mainMenuCard.Find("Menu footer");
                if (footer != null)
                    footer.gameObject.SetActive(false);
            }

            // 1. Zone Selection Screen
            Transform zoneLayerT = safe.Find("Zone select screen");
            GameObject zoneLayer = zoneLayerT != null ? zoneLayerT.gameObject : CreateLayer(safe, "Zone select screen");
            Transform zoneCardT = zoneLayer.transform.Find("Zone select card");
            if (zoneCardT == null)
            {
                var cardGo = new GameObject("Zone select card", typeof(RectTransform), typeof(Image));
                cardGo.layer = 5;
                cardGo.transform.SetParent(zoneLayer.transform, false);
                zoneCardT = cardGo.transform;
            }
            ApplyPanel(zoneCardT.GetComponent<Image>(), kit, HudSurface.Window);
            zoneCardT.GetComponent<Image>().raycastTarget = true;

            EnsureTextChild(zoneCardT, "Zone select eyebrow", IndonesianText.Labels["Zone select eyebrow"],
                kit, 13f, 2.2f, kit.Gold, FontStyles.Bold);
            var zEyebrow = zoneCardT.Find("Zone select eyebrow") as RectTransform;
            PositionTopCenter(zEyebrow, new Vector2(980f, 22f), -30f);
            zEyebrow.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            EnsureTextChild(zoneCardT, "Zone select title", IndonesianText.Labels["Zone select title"],
                kit, 38f, 3f, kit.Cream, FontStyles.Bold);
            var zTitle = zoneCardT.Find("Zone select title") as RectTransform;
            PositionTopCenter(zTitle, new Vector2(980f, 48f), -54f);
            var zTitleTxt = zTitle.GetComponent<TMP_Text>();
            zTitleTxt.alignment = TextAlignmentOptions.Center;
            if (kit.TitleMaterial != null) zTitleTxt.fontSharedMaterial = kit.TitleMaterial;

            EnsureImageChild(zoneCardT, "Zone select divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), zoneCardT.childCount);
            PositionTopCenter(zoneCardT.Find("Zone select divider") as RectTransform, new Vector2(980f, 10f), -108f);

            // 3 Zone Cards
            Button zoneABegin = BuildZoneCard(zoneCardT, "Zone A", -344f, kit,
                kit.ZoneAThumbnail, unlocked: true,
                "TERBUKA  •  BAB 01-02",
                IndonesianText.Labels["Zone A name"],
                IndonesianText.Labels["Zone A desc"],
                IndonesianText.Labels["Zone begin label"],
                out Image zoneAProgressFill, out TMP_Text zoneAProgressText);

            BuildZoneCard(zoneCardT, "Zone B", 0f, kit,
                kit.ZoneBThumbnail, unlocked: false,
                "TERKUNCI  •  BAB 03-04",
                IndonesianText.Labels["Zone B name"],
                IndonesianText.Labels["Zone B desc"],
                IndonesianText.Labels["Zone locked label"],
                out _, out _);

            BuildZoneCard(zoneCardT, "Zone C", 344f, kit,
                kit.ZoneCThumbnail, unlocked: false,
                "TERKUNCI  •  BAB 05",
                IndonesianText.Labels["Zone C name"],
                IndonesianText.Labels["Zone C desc"],
                IndonesianText.Labels["Zone locked label"],
                out _, out _);

            Button zoneBackBtn = EnsureStyledButton(zoneCardT, "Zone select back",
                IndonesianText.Labels["Zone select back label"], kit, false);
            var zoneBackRect = zoneBackBtn.GetComponent<RectTransform>();
            zoneBackRect.anchorMin = zoneBackRect.anchorMax = new Vector2(0.5f, 0f);
            zoneBackRect.pivot = new Vector2(0.5f, 0f);
            zoneBackRect.anchoredPosition = new Vector2(0f, 28f);
            zoneBackRect.sizeDelta = new Vector2(240f, 48f);

            zoneLayer.SetActive(false);

            // 2. Settings Screen
            Transform settingsLayerT = safe.Find("Settings screen");
            GameObject settingsLayer = settingsLayerT != null ? settingsLayerT.gameObject : CreateLayer(safe, "Settings screen");
            Transform settingsCardT = settingsLayer.transform.Find("Settings card");
            if (settingsCardT == null)
            {
                var cardGo = new GameObject("Settings card", typeof(RectTransform), typeof(Image));
                cardGo.layer = 5;
                cardGo.transform.SetParent(settingsLayer.transform, false);
                settingsCardT = cardGo.transform;
            }
            ApplyPanel(settingsCardT.GetComponent<Image>(), kit, HudSurface.Window);
            settingsCardT.GetComponent<Image>().raycastTarget = true;

            EnsureTextChild(settingsCardT, "Settings eyebrow", IndonesianText.Labels["Settings eyebrow"],
                kit, 13f, 2f, kit.Gold, FontStyles.Bold);
            var sEyebrow = settingsCardT.Find("Settings eyebrow") as RectTransform;
            PositionTopCenter(sEyebrow, new Vector2(580f, 22f), -30f);
            sEyebrow.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            EnsureTextChild(settingsCardT, "Settings title", IndonesianText.Labels["Settings title"],
                kit, 38f, 3f, kit.Cream, FontStyles.Bold);
            var sTitle = settingsCardT.Find("Settings title") as RectTransform;
            PositionTopCenter(sTitle, new Vector2(580f, 48f), -54f);
            var sTitleTxt = sTitle.GetComponent<TMP_Text>();
            sTitleTxt.alignment = TextAlignmentOptions.Center;
            if (kit.TitleMaterial != null) sTitleTxt.fontSharedMaterial = kit.TitleMaterial;

            EnsureImageChild(settingsCardT, "Settings divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), settingsCardT.childCount);
            PositionTopCenter(settingsCardT.Find("Settings divider") as RectTransform, new Vector2(580f, 10f), -108f);

            // Volume box
            Transform volBox = EnsureCardBox(settingsCardT, "Settings volume box", kit, -134f, 580f, 170f);
            EnsureTextChild(volBox, "Settings volume label", IndonesianText.Labels["Settings volume label"], kit, 13.5f, 1.5f, kit.Gold, FontStyles.Bold);
            PositionTopLeft(volBox.Find("Settings volume label") as RectTransform, 22f, -16f, 320f, 22f);
            EnsureTextChild(volBox, "Settings volume value", "100%", kit, 13.5f, 0.8f, kit.Cream, FontStyles.Bold);
            var volValRect = volBox.Find("Settings volume value") as RectTransform;
            PositionTopLeft(volValRect, 438f, -16f, 120f, 22f);
            volValRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Right;
            Slider settingsVolSlider = EnsureSlider(volBox, "Settings volume slider", kit, 22f, -52f, 536f, 26f);
            EnsureTextChild(volBox, "Settings ambience label", IndonesianText.Labels["Settings ambience label"], kit, 13.5f, 1.5f, kit.Gold, FontStyles.Bold);
            PositionTopLeft(volBox.Find("Settings ambience label") as RectTransform, 22f, -92f, 320f, 22f);
            EnsureTextChild(volBox, "Settings ambience value", "100%", kit, 13.5f, 0.8f, kit.Cream, FontStyles.Bold);
            var ambValRect = volBox.Find("Settings ambience value") as RectTransform;
            PositionTopLeft(ambValRect, 438f, -92f, 120f, 22f);
            ambValRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Right;
            Slider settingsAmbSlider = EnsureSlider(volBox, "Settings ambience slider", kit, 22f, -128f, 536f, 26f);

            // Quality box
            Transform qualBox = EnsureCardBox(settingsCardT, "Settings quality box", kit, -318f, 580f, 104f);
            EnsureTextChild(qualBox, "Settings quality label", IndonesianText.Labels["Settings quality label"], kit, 13.5f, 1.5f, kit.Gold, FontStyles.Bold);
            PositionTopLeft(qualBox.Find("Settings quality label") as RectTransform, 22f, -16f, 320f, 22f);
            Button qLow = EnsureStyledButton(qualBox, "Quality low", IndonesianText.Labels["Settings quality low"], kit, false);
            Button qMed = EnsureStyledButton(qualBox, "Quality med", IndonesianText.Labels["Settings quality med"], kit, false);
            Button qHigh = EnsureStyledButton(qualBox, "Quality high", IndonesianText.Labels["Settings quality high"], kit, false);
            PositionTopLeft(qLow.GetComponent<RectTransform>(), 22f, -50f, 170f, 44f);
            PositionTopLeft(qMed.GetComponent<RectTransform>(), 205f, -50f, 170f, 44f);
            PositionTopLeft(qHigh.GetComponent<RectTransform>(), 388f, -50f, 170f, 44f);

            // Controls quick reference box
            Transform ctrlBox = EnsureCardBox(settingsCardT, "Settings controls box", kit, -436f, 580f, 140f);
            EnsureTextChild(ctrlBox, "Settings controls header", IndonesianText.Labels["Settings controls header"], kit, 13.5f, 1.5f, kit.Gold, FontStyles.Bold);
            PositionTopLeft(ctrlBox.Find("Settings controls header") as RectTransform, 22f, -16f, 320f, 22f);
            EnsureTextChild(ctrlBox, "Settings controls list",
                "WASD  Bergerak   •   SHIFT  Berlari   •   SPASI  Melompat\nMOUSE  Putar Kamera   •   E  Interaksi   •   KLIK KIRI  Siram\nM  Peta Taktis   •   I / TAB  Tas   •   ESC  Jeda",
                kit, 14.5f, 0.3f, kit.Parchment, FontStyles.Normal);
            var ctrlListRect = ctrlBox.Find("Settings controls list") as RectTransform;
            PositionTopLeft(ctrlListRect, 22f, -44f, 536f, 88f);
            var ctrlListTxt = ctrlListRect.GetComponent<TMP_Text>();
            ctrlListTxt.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
            ctrlListTxt.lineSpacing = 8f;

            Button settingsBackBtn = EnsureStyledButton(settingsCardT, "Settings back",
                IndonesianText.Labels["Settings back label"], kit, false);
            var settingsBackRect = settingsBackBtn.GetComponent<RectTransform>();
            settingsBackRect.anchorMin = settingsBackRect.anchorMax = new Vector2(0.5f, 0f);
            settingsBackRect.pivot = new Vector2(0.5f, 0f);
            settingsBackRect.anchoredPosition = new Vector2(0f, 28f);
            settingsBackRect.sizeDelta = new Vector2(240f, 48f);

            settingsLayer.SetActive(false);

            // 3. Volunteer Briefing — remove eyebrow/promise and hold HARI PERTAMAMU in a large top-border container
            Transform briefingCard = FindNode(canvas.transform, "Volunteer briefing");
            if (briefingCard != null)
            {
                Transform bEyebrow = briefingCard.Find("Briefing eyebrow");
                if (bEyebrow != null) bEyebrow.gameObject.SetActive(false);

                Transform bNoFail = briefingCard.Find("No fail promise");
                if (bNoFail != null) bNoFail.gameObject.SetActive(false);

                Transform titleBadgeT = EnsureRectImage(
                    briefingCard,
                    "Briefing title badge",
                    kit.CardInset != null ? kit.CardInset : (kit.Tooltip != null ? kit.Tooltip : kit.Window),
                    Color.white,
                    briefingCard.childCount - 1);
                titleBadgeT.GetComponent<Image>().type = Image.Type.Sliced;
                var titleBadgeRect = titleBadgeT as RectTransform;
                titleBadgeRect.anchorMin = titleBadgeRect.anchorMax = new Vector2(0.5f, 1f);
                titleBadgeRect.pivot = new Vector2(0.5f, 0.5f);
                titleBadgeRect.anchoredPosition = Vector2.zero;
                titleBadgeRect.sizeDelta = new Vector2(540f, 84f);

                Transform bTitleT = FindNode(briefingCard, "Briefing title");
                if (bTitleT != null)
                {
                    if (bTitleT.parent != titleBadgeT) bTitleT.SetParent(titleBadgeT, false);
                    var bTitleRect = bTitleT as RectTransform;
                    StretchFull(bTitleRect);
                    bTitleRect.offsetMin = new Vector2(16f, 4f);
                    bTitleRect.offsetMax = new Vector2(-16f, -4f);
                    var bTitleTxt = bTitleT.GetComponent<TMP_Text>();
                    if (bTitleTxt != null)
                    {
                        bTitleTxt.enableAutoSizing = false;
                        bTitleTxt.fontSize = 46f;
                        bTitleTxt.alignment = TextAlignmentOptions.Center;
                        bTitleTxt.color = kit.Cream;
                        if (kit.TitleMaterial != null) bTitleTxt.fontSharedMaterial = kit.TitleMaterial;
                    }
                }
                titleBadgeT.SetAsLastSibling();

                EnsureImageChild(briefingCard, "Briefing divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                    Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), 2);
                PositionTopCenter(briefingCard.Find("Briefing divider") as RectTransform, new Vector2(728f, 10f), -58f);

                var bStory = briefingCard.Find("Briefing story") as RectTransform;
                if (bStory != null) PositionTopCenter(bStory, new Vector2(728f, 88f), -78f);

                EnsureImageChild(briefingCard, "Briefing steps inset", kit.CardInset != null ? kit.CardInset : kit.Tooltip,
                    Image.Type.Sliced, new Color(1f, 1f, 1f, 0.92f), 4);
                PositionTopCenter(briefingCard.Find("Briefing steps inset") as RectTransform, new Vector2(728f, 152f), -176f);

                var bSteps = briefingCard.Find("Briefing steps") as RectTransform;
                if (bSteps != null)
                {
                    bSteps.SetAsLastSibling();
                    PositionTopCenter(bSteps, new Vector2(692f, 132f), -186f);
                }

                // Keep Briefing targets TMP_Text for tests/smoke, hide visually via CanvasGroup
                var bTargets = briefingCard.Find("Briefing targets") as RectTransform;
                if (bTargets != null)
                {
                    var cg = bTargets.GetComponent<CanvasGroup>();
                    if (cg == null) cg = bTargets.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0f;
                    cg.blocksRaycasts = false;
                }

                Transform cardsRow = EnsureEmptyRect(briefingCard, "Briefing target cards", briefingCard.childCount);
                PositionTopCenter(cardsRow as RectTransform, new Vector2(728f, 68f), -344f);

                BuildBriefingTargetCard(cardsRow, 0, -273f, kit, kit.IconFire, "10", "TITIK API");
                BuildBriefingTargetCard(cardsRow, 1, -91f, kit, kit.IconRubble, "6", "PUING");
                BuildBriefingTargetCard(cardsRow, 2, 91f, kit, kit.IconSeedling, "5", "BIBIT");
                BuildBriefingTargetCard(cardsRow, 3, 273f, kit, kit.IconZone, "1–2", "ZONA");

                var beginBtn = briefingCard.Find("Enter Arunika") as RectTransform;
                if (beginBtn != null)
                {
                    beginBtn.sizeDelta = new Vector2(520f, 62f);
                    beginBtn.anchoredPosition = new Vector2(66f, -444f);
                    FixButtonLabel(beginBtn, 18f);
                }
                var backBtn = briefingCard.Find("Briefing back") as RectTransform;
                if (backBtn != null)
                {
                    backBtn.sizeDelta = new Vector2(190f, 62f);
                    backBtn.anchoredPosition = new Vector2(604f, -444f);
                    FixButtonLabel(backBtn, 16f);
                }
            }

            // 3. Achievements / Badges Screen
            Transform achLayerT = safe.Find("Achievements screen");
            GameObject achLayer = achLayerT != null ? achLayerT.gameObject : CreateLayer(safe, "Achievements screen");
            Transform achCardT = achLayer.transform.Find("Achievements card");
            if (achCardT == null)
            {
                var cardGo = new GameObject("Achievements card", typeof(RectTransform), typeof(Image));
                cardGo.layer = 5;
                cardGo.transform.SetParent(achLayer.transform, false);
                achCardT = cardGo.transform;
            }
            ApplyPanel(achCardT.GetComponent<Image>(), kit, HudSurface.Window);
            achCardT.GetComponent<Image>().raycastTarget = true;

            EnsureTextChild(achCardT, "Achievements eyebrow", IndonesianText.Labels["Achievements eyebrow"], kit, 13f, 2.2f, kit.Gold, FontStyles.Bold);
            var achEyeRect = achCardT.Find("Achievements eyebrow") as RectTransform;
            PositionTopCenter(achEyeRect, new Vector2(820f, 24f), -34f);
            achEyeRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            EnsureTextChild(achCardT, "Achievements title", IndonesianText.Labels["Achievements title"], kit, 32f, 2f, kit.Cream, FontStyles.Bold);
            var achTitleRect = achCardT.Find("Achievements title") as RectTransform;
            PositionTopCenter(achTitleRect, new Vector2(820f, 44f), -60f);
            var achTitleTxt = achTitleRect.GetComponent<TMP_Text>();
            achTitleTxt.alignment = TextAlignmentOptions.Center;
            if (kit.TitleMaterial != null) achTitleTxt.fontSharedMaterial = kit.TitleMaterial;

            EnsureImageChild(achCardT, "Achievements divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), 2);
            PositionTopCenter(achCardT.Find("Achievements divider") as RectTransform, new Vector2(820f, 10f), -114f);

            // Summary progress bar
            Transform achSummaryBox = EnsureRectImage(achCardT, "Achievements summary box",
                kit.CardInset != null ? kit.CardInset : kit.Tooltip,
                new Color(1f, 1f, 1f, 0.94f), achCardT.childCount);
            achSummaryBox.GetComponent<Image>().type = Image.Type.Sliced;
            PositionTopCenter(achSummaryBox as RectTransform, new Vector2(820f, 58f), -134f);
            EnsureTextChild(achSummaryBox, "Achievements summary label", "LENCANA TERBUKA  0 / 6", kit, 13f, 1.4f, kit.Gold, FontStyles.Bold);
            var achSumLbl = achSummaryBox.Find("Achievements summary label") as RectTransform;
            PositionTopCenter(achSumLbl, new Vector2(780f, 20f), -8f);
            achSumLbl.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            Transform achBarBg = EnsureRectImage(achSummaryBox, "Achievements bar bg", kit.BarFrame, Color.white, 1);
            achBarBg.GetComponent<Image>().type = Image.Type.Sliced;
            PositionTopCenter(achBarBg as RectTransform, new Vector2(760f, 12f), -34f);
            Transform achBarFillT = EnsureRectImage(achBarBg, "Achievements bar fill", kit.BarXpFill, Color.white, 0);
            StretchFull(achBarFillT as RectTransform);
            var achBarFillImg = achBarFillT.GetComponent<Image>();
            achBarFillImg.type = Image.Type.Filled;
            achBarFillImg.fillMethod = Image.FillMethod.Horizontal;
            achBarFillImg.fillAmount = 0f;

            // 2x3 Grid of Achievement Badges
            var badgeTitles = new[]
            {
                "RELAWAN BARU",
                "PEMADAM API",
                "PENJAGA HUTAN",
                "PEMBERSIH PUING",
                "PENANAM HARAPAN",
                "PAHLAWAN ARUNIKA"
            };
            var badgeDescs = new[]
            {
                "Memulai misi pemulihan di Zona A Arunika.",
                "Memadamkan titik api pertama di lapangan.",
                "Memadamkan seluruh titik api di zona bencana.",
                "Membersihkan seluruh puing bertanda.",
                "Menanam pohon pertama untuk memulihkan hutan.",
                "Menyelesaikan seluruh bab pemulihan Arunika."
            };
            var badgeIcons = new[]
            {
                kit.IconQuest,
                kit.IconFire,
                kit.IconTree,
                kit.IconRubble,
                kit.IconSeedling,
                kit.IconZone
            };

            var badgeCardBgs = new Image[6];
            var badgeSlotBgs = new Image[6];
            var badgeStatusLabels = new TMP_Text[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float xPos = col == 0 ? -210f : 210f;
                float yPos = -212f - row * 124f;
                BuildAchievementCard(
                    achCardT, i, xPos, yPos, kit, badgeIcons[i], badgeTitles[i], badgeDescs[i],
                    out badgeCardBgs[i], out badgeSlotBgs[i], out badgeStatusLabels[i]);
            }

            Button achBackBtn = EnsureStyledButton(achCardT, "Achievements back",
                IndonesianText.Labels["Achievements back label"], kit, false);
            var achBackRect = achBackBtn.GetComponent<RectTransform>();
            PositionTopCenter(achBackRect, new Vector2(260f, 52f), -612f);
            FixButtonLabel(achBackRect, 15f);
            achLayer.SetActive(false);

            // 4. Volunteer Name Entry Screen
            Transform nameLayerT = safe.Find("Name entry screen");
            GameObject nameLayer = nameLayerT != null ? nameLayerT.gameObject : CreateLayer(safe, "Name entry screen");
            Transform nameCardT = nameLayer.transform.Find("Name entry card");
            if (nameCardT == null)
            {
                var cardGo = new GameObject("Name entry card", typeof(RectTransform), typeof(Image));
                cardGo.layer = 5;
                cardGo.transform.SetParent(nameLayer.transform, false);
                nameCardT = cardGo.transform;
            }
            ApplyPanel(nameCardT.GetComponent<Image>(), kit, HudSurface.Window);
            nameCardT.GetComponent<Image>().raycastTarget = true;
            var nameCardRect = nameCardT as RectTransform;
            nameCardRect.anchorMin = nameCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            nameCardRect.pivot = new Vector2(0.5f, 0.5f);
            nameCardRect.anchoredPosition = Vector2.zero;
            nameCardRect.sizeDelta = new Vector2(620f, 440f);

            EnsureTextChild(nameCardT, "Name entry eyebrow", IndonesianText.Labels["Name entry eyebrow"],
                kit, 13f, 2.2f, kit.Gold, FontStyles.Bold);
            var nameEyebrowRect = nameCardT.Find("Name entry eyebrow") as RectTransform;
            PositionTopCenter(nameEyebrowRect, new Vector2(560f, 22f), -30f);
            nameEyebrowRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            EnsureTextChild(nameCardT, "Name entry title", IndonesianText.Labels["Name entry title"],
                kit, 38f, 2.5f, kit.Cream, FontStyles.Bold);
            var nameTitleRect = nameCardT.Find("Name entry title") as RectTransform;
            PositionTopCenter(nameTitleRect, new Vector2(560f, 52f), -56f);
            var nameTitleTxt = nameTitleRect.GetComponent<TMP_Text>();
            nameTitleTxt.alignment = TextAlignmentOptions.Center;
            if (kit.TitleMaterial != null) nameTitleTxt.fontSharedMaterial = kit.TitleMaterial;

            EnsureImageChild(nameCardT, "Name entry divider", kit.Divider != null ? kit.Divider : kit.Ribbon,
                Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), nameCardT.childCount);
            PositionTopCenter(nameCardT.Find("Name entry divider") as RectTransform, new Vector2(560f, 10f), -112f);

            EnsureTextChild(nameCardT, "Name entry description", IndonesianText.Labels["Name entry description"],
                kit, 15f, 0.2f, kit.Parchment, FontStyles.Normal);
            var nameDescRect = nameCardT.Find("Name entry description") as RectTransform;
            PositionTopCenter(nameDescRect, new Vector2(500f, 56f), -132f);
            var nameDescTxt = nameDescRect.GetComponent<TMP_Text>();
            nameDescTxt.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
            nameDescTxt.alignment = TextAlignmentOptions.Center;
            nameDescTxt.textWrappingMode = TextWrappingModes.Normal;

            TMP_InputField nameField = EnsureNameField(nameCardT, "Name input", kit);
            PositionTopCenter(nameField.GetComponent<RectTransform>(), new Vector2(500f, 62f), -208f);

            Button nameConfirmBtn = EnsureStyledButton(nameCardT, "Name confirm",
                IndonesianText.Labels["Name entry confirm label"], kit, true);
            var nameConfirmRect = nameConfirmBtn.GetComponent<RectTransform>();
            PositionTopLeft(nameConfirmRect, 40f, -302f, 360f, 56f);
            FixButtonLabel(nameConfirmRect, 16f);

            Button nameBackBtn = EnsureStyledButton(nameCardT, "Name back",
                IndonesianText.Labels["Name entry back label"], kit, false);
            ApplyCustomButtonStyle(
                nameBackBtn,
                kit.ButtonAccentNormal != null ? kit.ButtonAccentNormal : kit.ButtonSecondaryNormal,
                kit.ButtonAccentNormal != null ? kit.ButtonAccentNormal : kit.ButtonSecondaryHover,
                kit.ButtonAccentPressed != null ? kit.ButtonAccentPressed : kit.ButtonSecondaryPressed,
                kit.Cream);
            var nameBackRect = nameBackBtn.GetComponent<RectTransform>();
            PositionTopLeft(nameBackRect, 420f, -302f, 160f, 56f);
            FixButtonLabel(nameBackRect, 14f);

            nameLayer.SetActive(false);

            // Wire MenuScreensController and HudReferences
            var menuController = canvas.GetComponent<MenuScreensController>() ?? canvas.gameObject.AddComponent<MenuScreensController>();
            menuController.Configure(
                settingsVolSlider,
                volValRect.GetComponent<TMP_Text>(),
                new[] { qLow, qMed, qHigh },
                zoneAProgressFill,
                zoneAProgressText);
            menuController.ConfigureAmbience(settingsAmbSlider, ambValRect.GetComponent<TMP_Text>());
            menuController.ConfigureMainMenu(
                continueBtn,
                startMenuBtn,
                kit);
            menuController.ConfigureAchievements(
                achBarFillImg,
                achSumLbl.GetComponent<TMP_Text>(),
                badgeCardBgs,
                badgeSlotBgs,
                badgeStatusLabels);
            menuController.RefreshAchievements();

            var hud = Object.FindFirstObjectByType<RimbaraHud>(FindObjectsInactive.Include);
            if (hud != null && hud.View != null)
            {
                hud.View.ZoneSelect = zoneLayer;
                hud.View.Settings = settingsLayer;
                hud.View.Achievements = achLayer;
                hud.View.NameEntry = nameLayer;
                hud.View.NameInput = nameField;
                hud.View.NameConfirm = nameConfirmBtn;
                hud.View.NameBack = nameBackBtn;
                hud.View.Continue = continueBtn;
                hud.View.OpenSettings = settingsOpenBtn;
                hud.View.OpenAchievements = achievementsOpenBtn;
                hud.View.SettingsBack = settingsBackBtn;
                hud.View.AchievementsBack = achBackBtn;
                hud.View.ZoneSelectBack = zoneBackBtn;
                hud.View.ZoneABegin = zoneABegin;
                hud.View.MenuScreens = menuController;
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(hud);
#endif
            }
        }

        private static void ApplyCustomButtonStyle(Button button, Sprite normal, Sprite hover, Sprite pressed, Color labelColor)
        {
            if (button == null || normal == null) return;
            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = normal;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover != null ? hover : normal,
                pressedSprite = pressed != null ? pressed : normal,
                selectedSprite = hover != null ? hover : normal,
                disabledSprite = normal
            };
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = labelColor;
        }

        private static void FixButtonLabel(RectTransform btnRect, float maxFontSize)
        {
            if (btnRect == null) return;
            var txt = btnRect.GetComponentInChildren<TMP_Text>(true);
            if (txt == null) return;
            StretchFull(txt.rectTransform);
            txt.rectTransform.offsetMin = new Vector2(8f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-8f, -4f);
            txt.alignment = TextAlignmentOptions.Center;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 11f;
            txt.fontSizeMax = maxFontSize;
            txt.fontSize = maxFontSize;
        }

        private static GameObject CreateLayer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        private static Transform EnsureCardBox(Transform parent, string name, UiKit kit, float y, float width, float height)
        {
            Transform box = EnsureRectImage(parent, name, kit.CardInset != null ? kit.CardInset : kit.Tooltip,
                new Color(1f, 1f, 1f, 0.94f), parent.childCount);
            box.GetComponent<Image>().type = Image.Type.Sliced;
            PositionTopCenter(box as RectTransform, new Vector2(width, height), y);
            return box;
        }

        private static void BuildAchievementCard(
            Transform parent,
            int index,
            float xOffset,
            float topY,
            UiKit kit,
            Sprite icon,
            string titleCopy,
            string descCopy,
            out Image cardBg,
            out Image slotBg,
            out TMP_Text statusLabel)
        {
            string cardName = "AchievementCard " + index;
            Transform cardT = EnsureRectImage(parent, cardName,
                kit.CardInset != null ? kit.CardInset : kit.Tooltip,
                new Color(1f, 1f, 1f, 0.96f), parent.childCount);
            cardBg = cardT.GetComponent<Image>();
            cardBg.type = Image.Type.Sliced;
            var rect = cardT as RectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(xOffset, topY);
            rect.sizeDelta = new Vector2(400f, 110f);

            Transform slotT = EnsureRectImage(cardT, "AchSlot " + index,
                kit.SlotSelected != null ? kit.SlotSelected : kit.SlotEmpty,
                Color.white, 0);
            slotBg = slotT.GetComponent<Image>();
            slotBg.type = Image.Type.Sliced;
            var slotRect = slotT as RectTransform;
            slotRect.anchorMin = slotRect.anchorMax = new Vector2(0f, 0.5f);
            slotRect.pivot = new Vector2(0f, 0.5f);
            slotRect.anchoredPosition = new Vector2(16f, 0f);
            slotRect.sizeDelta = new Vector2(68f, 68f);

            Transform iconT = EnsureRectImage(slotT, "AchIcon " + index, icon, Color.white, 0);
            var iconRect = iconT as RectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(40f, 40f);
            iconT.GetComponent<Image>().preserveAspect = true;

            EnsureTextChild(cardT, "AchTitle " + index, titleCopy, kit, 15f, 0.8f, kit.Cream, FontStyles.Bold);
            var tRect = cardT.Find("AchTitle " + index) as RectTransform;
            tRect.anchorMin = tRect.anchorMax = new Vector2(0f, 1f);
            tRect.pivot = new Vector2(0f, 1f);
            tRect.anchoredPosition = new Vector2(96f, -16f);
            tRect.sizeDelta = new Vector2(190f, 24f);
            tRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Left;

            EnsureTextChild(cardT, "AchStatus " + index, IndonesianText.Labels["Badge locked label"], kit, 11f, 1.4f, kit.Muted, FontStyles.Bold);
            var sRect = cardT.Find("AchStatus " + index) as RectTransform;
            sRect.anchorMin = sRect.anchorMax = new Vector2(1f, 1f);
            sRect.pivot = new Vector2(1f, 1f);
            sRect.anchoredPosition = new Vector2(-14f, -18f);
            sRect.sizeDelta = new Vector2(92f, 20f);
            statusLabel = sRect.GetComponent<TMP_Text>();
            statusLabel.alignment = TextAlignmentOptions.Right;

            EnsureTextChild(cardT, "AchDesc " + index, descCopy, kit, 13f, 0f, kit.Parchment, FontStyles.Normal);
            var dRect = cardT.Find("AchDesc " + index) as RectTransform;
            dRect.anchorMin = dRect.anchorMax = new Vector2(0f, 1f);
            dRect.pivot = new Vector2(0f, 1f);
            dRect.anchoredPosition = new Vector2(96f, -44f);
            dRect.sizeDelta = new Vector2(288f, 52f);
            var dTxt = dRect.GetComponent<TMP_Text>();
            dTxt.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
            dTxt.alignment = TextAlignmentOptions.TopLeft;
            dTxt.textWrappingMode = TextWrappingModes.Normal;
        }

        private static void BuildBriefingTargetCard(
            Transform parent, int index, float xOffset, UiKit kit, Sprite icon, string valueCopy, string labelCopy)
        {
            string cardName = "TargetCard " + index;
            Transform cardT = EnsureRectImage(parent, cardName,
                kit.RowInset != null ? kit.RowInset : (kit.CardInset != null ? kit.CardInset : kit.Inset),
                new Color(1f, 1f, 1f, 0.96f), index);
            cardT.GetComponent<Image>().type = Image.Type.Sliced;
            var rect = cardT as RectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(xOffset, 0f);
            rect.sizeDelta = new Vector2(170f, 68f);

            Transform iconT = EnsureRectImage(cardT, "TargetCard icon " + index, icon, Color.white, 0);
            var iconRect = iconT as RectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(14f, 0f);
            iconRect.sizeDelta = new Vector2(32f, 32f);
            iconT.GetComponent<Image>().preserveAspect = true;

            EnsureTextChild(cardT, "TargetCard value " + index, valueCopy, kit, 20f, 0.8f, kit.Cream, FontStyles.Bold);
            var valRect = cardT.Find("TargetCard value " + index) as RectTransform;
            valRect.anchorMin = valRect.anchorMax = new Vector2(0f, 0.5f);
            valRect.pivot = new Vector2(0f, 0.5f);
            valRect.anchoredPosition = new Vector2(54f, 10f);
            valRect.sizeDelta = new Vector2(106f, 24f);
            valRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Left;

            EnsureTextChild(cardT, "TargetCard label " + index, labelCopy, kit, 11f, 1.2f, kit.Gold, FontStyles.Bold);
            var lblRect = cardT.Find("TargetCard label " + index) as RectTransform;
            lblRect.anchorMin = lblRect.anchorMax = new Vector2(0f, 0.5f);
            lblRect.pivot = new Vector2(0f, 0.5f);
            lblRect.anchoredPosition = new Vector2(54f, -12f);
            lblRect.sizeDelta = new Vector2(106f, 18f);
            lblRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Left;
        }

        private static Button BuildZoneCard(
            Transform parent,
            string prefix,
            float xOffset,
            UiKit kit,
            Sprite thumbnail,
            bool unlocked,
            string badgeCopy,
            string titleCopy,
            string descCopy,
            string buttonCopy,
            out Image progressFill,
            out TMP_Text progressText)
        {
            string cardName = prefix + " card";
            Transform cardT = EnsureRectImage(parent, cardName,
                kit.CardInset != null ? kit.CardInset : kit.Tooltip,
                unlocked ? new Color(1f, 1f, 1f, 0.98f) : new Color(0.68f, 0.64f, 0.58f, 0.90f),
                parent.childCount);
            cardT.GetComponent<Image>().type = Image.Type.Sliced;
            var cardRect = cardT as RectTransform;
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(xOffset, -14f);
            cardRect.sizeDelta = new Vector2(320f, 480f);

            // Thumbnail box
            Transform thumbT = EnsureRectImage(cardT, prefix + " thumbnail", thumbnail,
                unlocked ? Color.white : new Color(0.32f, 0.30f, 0.28f, 1f), 0);
            PositionTopCenter(thumbT as RectTransform, new Vector2(284f, 168f), -18f);
            thumbT.GetComponent<Image>().preserveAspect = false;

            Transform bezelT = EnsureRectImage(thumbT, prefix + " bezel", kit.RadarBezel, Color.white, 1);
            StretchFull(bezelT as RectTransform);
            bezelT.GetComponent<Image>().type = Image.Type.Sliced;

            Transform lockOverlay = thumbT.Find(prefix + " lock badge");
            if (!unlocked)
            {
                if (lockOverlay == null)
                    lockOverlay = EnsureRectImage(thumbT, prefix + " lock badge", kit.RowInset != null ? kit.RowInset : kit.Tooltip,
                        new Color(0.08f, 0.06f, 0.04f, 0.88f), 2);
                lockOverlay.gameObject.SetActive(true);
                var lockRect = lockOverlay as RectTransform;
                lockRect.anchorMin = lockRect.anchorMax = new Vector2(0.5f, 0.5f);
                lockRect.pivot = new Vector2(0.5f, 0.5f);
                lockRect.anchoredPosition = Vector2.zero;
                lockRect.sizeDelta = new Vector2(148f, 36f);
                lockOverlay.GetComponent<Image>().type = Image.Type.Sliced;
                EnsureTextChild(lockOverlay, prefix + " lock text", "TERKUNCI", kit, 13f, 2f, kit.Muted, FontStyles.Bold);
                var lt = lockOverlay.Find(prefix + " lock text") as RectTransform;
                StretchFull(lt);
                lt.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            }
            else if (lockOverlay != null)
            {
                lockOverlay.gameObject.SetActive(false);
            }

            // Badge
            EnsureTextChild(cardT, prefix + " badge", badgeCopy, kit, 11.5f, 1.5f,
                unlocked ? kit.Gold : kit.Muted, FontStyles.Bold);
            PositionTopCenter(cardT.Find(prefix + " badge") as RectTransform, new Vector2(280f, 18f), -198f);

            // Title
            EnsureTextChild(cardT, prefix + " name", titleCopy, kit, 20f, 1.2f,
                unlocked ? kit.Cream : kit.Muted, FontStyles.Bold);
            PositionTopCenter(cardT.Find(prefix + " name") as RectTransform, new Vector2(280f, 28f), -220f);

            // Description
            EnsureTextChild(cardT, prefix + " desc", descCopy, kit, 13.5f, 0.2f,
                unlocked ? kit.Parchment : kit.Muted, FontStyles.Normal);
            var descRect = cardT.Find(prefix + " desc") as RectTransform;
            PositionTopCenter(descRect, new Vector2(280f, 68f), -254f);
            var descTxt = descRect.GetComponent<TMP_Text>();
            descTxt.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
            descTxt.textWrappingMode = TextWrappingModes.Normal;

            // Progress label + bar
            EnsureTextChild(cardT, prefix + " progress text",
                unlocked ? "PROGRES  0%" : "SELESAIKAN ZONA SEBELUMNYA",
                kit, 11.5f, 1f, unlocked ? kit.Gold : kit.Muted, FontStyles.Bold);
            PositionTopCenter(cardT.Find(prefix + " progress text") as RectTransform, new Vector2(280f, 18f), -336f);

            Transform barBg = EnsureRectImage(cardT, prefix + " bar bg",
                kit.BarFrame != null ? kit.BarFrame : kit.Inset, Color.white, cardT.childCount);
            barBg.GetComponent<Image>().type = Image.Type.Sliced;
            PositionTopCenter(barBg as RectTransform, new Vector2(280f, 14f), -360f);

            Transform barFillT = EnsureRectImage(barBg, prefix + " bar fill",
                kit.BarXpFill != null ? kit.BarXpFill : kit.BarHealthFill,
                unlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.4f), 0);
            var fillRect = barFillT as RectTransform;
            StretchFull(fillRect);
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);
            progressFill = barFillT.GetComponent<Image>();
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;
            progressText = cardT.Find(prefix + " progress text").GetComponent<TMP_Text>();

            // Action button
            Button btn = EnsureStyledButton(cardT, prefix + " begin", buttonCopy, kit, unlocked);
            btn.interactable = unlocked;
            var btnRect = btn.GetComponent<RectTransform>();
            btnRect.anchorMin = btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.anchoredPosition = new Vector2(0f, 22f);
            btnRect.sizeDelta = new Vector2(280f, 48f);
            return btn;
        }

        private static Button EnsureStyledButton(Transform parent, string name, string copy, UiKit kit, bool primary)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                go.layer = 5;
                go.transform.SetParent(parent, false);
                var lbl = new GameObject(name + " label", typeof(RectTransform), typeof(TextMeshProUGUI));
                lbl.layer = 5;
                lbl.transform.SetParent(go.transform, false);
                StretchFull(lbl.GetComponent<RectTransform>());
            }

            var btn = go.GetComponent<Button>();
            var img = go.GetComponent<Image>();
            ApplyButton(btn, img, kit, primary);
            if (go.GetComponent<ButtonHoverAnimation>() == null)
                go.AddComponent<ButtonHoverAnimation>();

            var txt = go.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.text = copy;
                txt.font = kit.HeadingFont;
                txt.fontStyle = FontStyles.SmallCaps;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 11f;
                txt.fontSizeMax = 15f;
                txt.fontSize = 15f;
                txt.color = kit.Cream;
                txt.alignment = TextAlignmentOptions.Center;
                txt.raycastTarget = false;
            }
            return btn;
        }

        private static Slider EnsureSlider(Transform parent, string name, UiKit kit, float x, float y, float width, float height)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Slider));
                go.layer = 5;
                go.transform.SetParent(parent, false);

                var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
                bg.layer = 5;
                bg.transform.SetParent(go.transform, false);
                StretchFull(bg.GetComponent<RectTransform>());

                var fillArea = new GameObject("Fill Area", typeof(RectTransform));
                fillArea.layer = 5;
                fillArea.transform.SetParent(go.transform, false);
                StretchFull(fillArea.GetComponent<RectTransform>());

                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                fill.layer = 5;
                fill.transform.SetParent(fillArea.transform, false);
                StretchFull(fill.GetComponent<RectTransform>());

                var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
                handleArea.layer = 5;
                handleArea.transform.SetParent(go.transform, false);
                StretchFull(handleArea.GetComponent<RectTransform>());

                var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
                handle.layer = 5;
                handle.transform.SetParent(handleArea.transform, false);
                handle.GetComponent<RectTransform>().sizeDelta = new Vector2(24f, 24f);

                var slider = go.GetComponent<Slider>();
                slider.fillRect = fill.GetComponent<RectTransform>();
                slider.handleRect = handle.GetComponent<RectTransform>();
                slider.targetGraphic = handle.GetComponent<Image>();
                slider.minValue = 0f;
                slider.maxValue = 1f;
                slider.value = 1f;
            }

            PositionTopLeft(go.GetComponent<RectTransform>(), x, y, width, height);
            var bgImg = go.transform.Find("Background")?.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = kit.SliderTrack;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            var fillImg = go.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
            if (fillImg != null)
            {
                fillImg.sprite = kit.SliderFill;
                fillImg.type = Image.Type.Filled;
                fillImg.fillMethod = Image.FillMethod.Horizontal;
                fillImg.color = kit.Gold;
            }
            var handleImg = go.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
            if (handleImg != null)
            {
                handleImg.sprite = kit.SliderHandle;
                handleImg.type = Image.Type.Simple;
                handleImg.color = Color.white;
            }
            return go.GetComponent<Slider>();
        }

        private static TMP_InputField EnsureNameField(Transform parent, string name, UiKit kit)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
                go.layer = 5;
                go.transform.SetParent(parent, false);

                var area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
                area.layer = 5;
                area.transform.SetParent(go.transform, false);
                StretchFull(area.GetComponent<RectTransform>());
                var areaRect = area.GetComponent<RectTransform>();
                areaRect.offsetMin = new Vector2(18f, 8f);
                areaRect.offsetMax = new Vector2(-18f, -8f);

                var placeholder = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
                placeholder.layer = 5;
                placeholder.transform.SetParent(area.transform, false);
                StretchFull(placeholder.GetComponent<RectTransform>());

                var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                text.layer = 5;
                text.transform.SetParent(area.transform, false);
                StretchFull(text.GetComponent<RectTransform>());

                var input = go.GetComponent<TMP_InputField>();
                input.textViewport = areaRect;
                input.textComponent = text.GetComponent<TMP_Text>();
                input.placeholder = placeholder.GetComponent<Graphic>();
                input.lineType = TMP_InputField.LineType.SingleLine;
                input.contentType = TMP_InputField.ContentType.Standard;
                input.richText = false;
                input.customCaretColor = true;
                input.caretWidth = 2;
            }

            var field = go.GetComponent<TMP_InputField>();
            var image = go.GetComponent<Image>();
            image.sprite = kit.InputField != null ? kit.InputField : kit.Inset;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;
            field.targetGraphic = image;
            field.characterLimit = PlayerProfile.MaxNameLength;
            field.caretColor = kit.Ink;

            TMP_Text fieldText = go.transform.Find("Text Area/Text")?.GetComponent<TMP_Text>();
            if (fieldText != null)
            {
                fieldText.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
                fieldText.fontSize = 22f;
                fieldText.fontStyle = FontStyles.Normal;
                fieldText.color = kit.Ink;
                fieldText.alignment = TextAlignmentOptions.MidlineLeft;
                fieldText.characterSpacing = 0.5f;
                fieldText.raycastTarget = false;
                fieldText.textWrappingMode = TextWrappingModes.NoWrap;
            }

            TMP_Text fieldPlaceholder = go.transform.Find("Text Area/Placeholder")?.GetComponent<TMP_Text>();
            if (fieldPlaceholder != null)
            {
                fieldPlaceholder.font = kit.BodyFont != null ? kit.BodyFont : kit.HeadingFont;
                fieldPlaceholder.fontSize = 20f;
                fieldPlaceholder.fontStyle = FontStyles.Italic;
                fieldPlaceholder.color = new Color(kit.Ink.r, kit.Ink.g, kit.Ink.b, 0.45f);
                fieldPlaceholder.alignment = TextAlignmentOptions.MidlineLeft;
                fieldPlaceholder.text = IndonesianText.Labels["Name entry placeholder"];
                fieldPlaceholder.raycastTarget = false;
                fieldPlaceholder.textWrappingMode = TextWrappingModes.NoWrap;
            }

            return field;
        }

        /// <summary>
        /// Adds the storyline-only HUD nodes: the top-right mission card and the
        /// post-cinematic welcome layer. Idempotent; safe to re-run on the
        /// prefab without touching the scene.
        /// </summary>
        public static void EnsureStorylineNodes(Transform root, UiKit kit)
        {
            if (root == null || kit == null) return;
            Transform safe = root.Find("Safe area") ?? root;

            // The screen-level heading card was a misread; the mission title
            // belongs in the progress panel's top-border badge instead.
            Transform staleHeading = safe.Find("Mission heading");
            if (staleHeading != null) UnityEngine.Object.DestroyImmediate(staleHeading.gameObject);
            Transform progressHeader = FindNode(root, "Progress header label");
            if (progressHeader != null && progressHeader.TryGetComponent(out TMP_Text headerText))
            {
                headerText.enableAutoSizing = true;
                headerText.fontSizeMin = 11f;
                headerText.fontSizeMax = 18f;
            }

            Transform mission = EnsureRectImage(safe, "Mission card", kit.Window, Color.white, safe.childCount);
            mission.SetAsLastSibling();
            var missionImage = mission.GetComponent<Image>();
            missionImage.type = Image.Type.Sliced;
            missionImage.raycastTarget = false;
            var missionRect = (RectTransform)mission;
            missionRect.anchorMin = missionRect.anchorMax = new Vector2(1f, 1f);
            missionRect.pivot = new Vector2(1f, 1f);
            missionRect.anchoredPosition = new Vector2(0f, -18f);
            missionRect.sizeDelta = new Vector2(428f, 116f);
            if (mission.GetComponent<HudSurfaceTag>() == null)
                mission.gameObject.AddComponent<HudSurfaceTag>().surface = HudSurface.Window;

            EnsureTextChild(mission, "Mission card number",
                "PROLOG  <sprite name=\"diamond\" tint=1>  POSKO DARURAT", kit, 12f, 1.4f, kit.Gold, FontStyles.Bold);
            PositionTopLeft(mission.Find("Mission card number") as RectTransform, 18f, -12f, 392f, 18f);
            EnsureTextChild(mission, "Mission card title", "KEDATANGAN", kit, 20f, 1f, kit.Cream, FontStyles.Bold);
            PositionTopLeft(mission.Find("Mission card title") as RectTransform, 18f, -34f, 392f, 28f);
            EnsureTextChild(mission, "Mission card description",
                "Datangi posko darurat. Tekan E untuk berbicara dengan koordinator.", kit, 12f, 0.2f, kit.Parchment);
            Transform description = mission.Find("Mission card description");
            PositionTopLeft(description as RectTransform, 18f, -64f, 392f, 44f);
            var descriptionText = description.GetComponent<TMP_Text>();
            descriptionText.textWrappingMode = TextWrappingModes.Normal;
            descriptionText.overflowMode = TextOverflowModes.Truncate;
            descriptionText.lineSpacing = 0f;

            Transform layer = EnsureEmptyRect(root, "Welcome layer", root.childCount);
            layer.SetAsLastSibling();
            StretchFull((RectTransform)layer);
            EnsureCanvasGroup(layer).alpha = 0f;

            Transform scrim = EnsureRectImage(layer, "Welcome scrim", null,
                new Color(0.015f, 0.03f, 0.025f, 0.94f), 0);
            StretchFull((RectTransform)scrim);
            var scrimImage = scrim.GetComponent<Image>();
            scrimImage.enabled = true;
            scrimImage.raycastTarget = true;
            var scrimButton = scrim.GetComponent<Button>();
            if (scrimButton == null) scrimButton = scrim.gameObject.AddComponent<Button>();
            scrimButton.transition = Selectable.Transition.None;
            scrimButton.targetGraphic = scrimImage;

            Transform card = EnsureRectImage(layer, "Welcome card", kit.Window, Color.white, 1);
            var cardRect = (RectTransform)card;
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(760f, 420f);
            card.GetComponent<Image>().type = Image.Type.Sliced;
            if (card.GetComponent<HudSurfaceTag>() == null)
                card.gameObject.AddComponent<HudSurfaceTag>().surface = HudSurface.Window;
            EnsureCanvasGroup(card).alpha = 0f;

            Transform greeting = EnsureEmptyRect(card, "Welcome greeting", 0);
            StretchFull((RectTransform)greeting);
            EnsureCanvasGroup(greeting).alpha = 0f;

            EnsureTextChild(greeting, "Welcome eyebrow", "PROGRAM RELAWAN PEMULIHAN HUTAN",
                kit, 13f, 2f, kit.Gold, FontStyles.Bold);
            Transform eyebrow = greeting.Find("Welcome eyebrow");
            PositionTopCenter(eyebrow as RectTransform, new Vector2(700f, 24f), -36f);
            eyebrow.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            EnsureTextChild(greeting, "Welcome title", "SELAMAT DATANG,\nRELAWAN", kit, 40f, 2f, kit.Cream, FontStyles.Bold);
            Transform title = greeting.Find("Welcome title");
            PositionTopCenter(title as RectTransform, new Vector2(700f, 104f), -70f);
            title.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            EnsureTextChild(greeting, "Welcome body",
                "Hutan Arunika menunggu uluran tanganmu.\nTemui koordinator di posko darurat untuk memulai misi pertama.",
                kit, 18f, 0.2f, kit.Parchment);
            Transform body = greeting.Find("Welcome body");
            PositionTopCenter(body as RectTransform, new Vector2(660f, 80f), -196f);
            var bodyText = body.GetComponent<TMP_Text>();
            bodyText.alignment = TextAlignmentOptions.Center;
            bodyText.textWrappingMode = TextWrappingModes.Normal;

            Transform logo = EnsureEmptyRect(card, "Welcome logo", 1);
            StretchFull((RectTransform)logo);
            EnsureCanvasGroup(logo).alpha = 0f;
            EnsureTextChild(logo, "Welcome logo title", "RIMBARA", kit, 64f, 5f, kit.Gold, FontStyles.Bold);
            Transform logoTitle = logo.Find("Welcome logo title");
            PositionTopCenter(logoTitle as RectTransform, new Vector2(700f, 100f), -112f);
            logoTitle.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            EnsureTextChild(logo, "Welcome logo subtitle", "DARI ABU MENUJU KEHIDUPAN",
                kit, 18f, 2.4f, kit.Cream, FontStyles.Bold);
            Transform logoSubtitle = logo.Find("Welcome logo subtitle");
            PositionTopCenter(logoSubtitle as RectTransform, new Vector2(700f, 30f), -232f);
            logoSubtitle.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            Transform skip = EnsureRectImage(layer, "Welcome skip", kit.ButtonSecondaryNormal, Color.white, 2);
            var skipRect = (RectTransform)skip;
            skipRect.anchorMin = skipRect.anchorMax = new Vector2(0.5f, 0f);
            skipRect.pivot = new Vector2(0.5f, 0f);
            skipRect.anchoredPosition = new Vector2(0f, 54f);
            skipRect.sizeDelta = new Vector2(320f, 46f);
            var skipButton = skip.GetComponent<Button>();
            if (skipButton == null) skipButton = skip.gameObject.AddComponent<Button>();
            ApplyButton(skipButton, skip.GetComponent<Image>(), kit, false);
            EnsureTextChild(skip, "Welcome skip label",
                "LEWATI  <sprite name=\"diamond\" tint=1>  SPASI", kit, 15f, 1.2f, kit.Cream, FontStyles.Bold);
            var skipLabelRect = (RectTransform)skip.Find("Welcome skip label");
            skipLabelRect.anchorMin = Vector2.zero;
            skipLabelRect.anchorMax = Vector2.one;
            skipLabelRect.offsetMin = new Vector2(12f, 6f);
            skipLabelRect.offsetMax = new Vector2(-12f, -6f);
            skipLabelRect.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
        }

        private static CanvasGroup EnsureCanvasGroup(Transform target)
        {
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        private static void PositionTopCenter(RectTransform rect, Vector2 size, float topY)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, topY);
            rect.sizeDelta = size;
        }

        private static void PositionTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void EnsureSafeArea(Canvas canvas)
        {
            RectTransform safe = canvas.transform.Find("Safe area") as RectTransform;
            if (safe == null)
            {
                var go = new GameObject("Safe area", typeof(RectTransform), typeof(SafeAreaFitter));
                go.layer = 5;
                safe = go.GetComponent<RectTransform>();
                safe.SetParent(canvas.transform, false);
                safe.SetAsFirstSibling();
            }
            string[] layers = { "Gameplay HUD", "Menu dimmer", "Main menu", "Name entry screen", "Zone select screen", "Settings screen", "Briefing screen", "Controls screen", "Pause screen", "Ending screen" };
            foreach (string name in layers)
            {
                Transform layer = canvas.transform.Find(name);
                if (layer != null && layer.parent != safe) layer.SetParent(safe, false);
            }
        }
    }
}
