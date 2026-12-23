using System.Collections.Generic;
using System.Globalization;
using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The Showcase's controls, on a <see cref="SidePanel"/> that looks and behaves as the Sandbox's does:
    /// from the top, the model picker once the list holds more than one model, the preset angles and the
    /// anti-aliasing, the turntable and the model's named points, then a section for each kind of control the shown model
    /// offers (its owner's color, engine, maneuvers, charge and flight) and none for those it does not.
    /// It shows the model's state every frame and hands every edit to the <see cref="Showcase"/> or the
    /// model's controls. While the model flies, the engine buttons and the thruster buttons show what its motion
    /// gives and cannot be changed. Nothing here is saved.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShowcasePanel : MonoBehaviour
    {
        const string OnClass = "side-panel__button--on";
        const string FirstHeadingClass = "side-panel__heading--first";
        const string ChosenClass = "color-picker__swatch--chosen";
        const string OpenClass = "color-picker__swatch--open";

        static readonly string[] ManeuverNames = { "Pitch up", "Pitch down", "Roll left", "Roll right", "Lift", "Lower" };
        static readonly DartThrust[] Pushes =
        {
            new DartThrust(0, 0, 1), new DartThrust(0, 0, -1),
            new DartThrust(0, 1, 0), new DartThrust(0, -1, 0),
            new DartThrust(1, 0, 0), new DartThrust(-1, 0, 0),
        };

        // The anti-aliasing a camera stack can have: temporal anti-aliasing is not one of them.
        static readonly AntialiasingMode[] Smoothings =
            { AntialiasingMode.None, AntialiasingMode.FastApproximateAntialiasing, AntialiasingMode.SubpixelMorphologicalAntiAliasing };

        static readonly string[] SmoothingNames = { "Off", "FXAA", "SMAA" };

        // The six player colors and neutral gray, from the palette.
        static readonly Faction[] Owners =
            { Faction.Blue, Faction.Red, Faction.Green, Faction.Yellow, Faction.Purple, Faction.Orange, Faction.Neutral };

        [SerializeField] UIDocument document;

        readonly Button[] engineButtons = new Button[2];
        readonly Button[] maneuverButtons = new Button[ManeuverNames.Length];
        readonly List<Button> swatches = new List<Button>();

        Showcase showcase;
        SidePanel side;
        ShowcaseMarkers markers;
        VisualElement modelSection;
        DropdownField modelField;
        Label viewHeading;
        Toggle turntableToggle;
        VisualElement pointsSection;
        Toggle pointsToggle;
        VisualElement colorSection;
        Button otherSwatch;
        VisualElement pickerBox;
        ColorPicker picker;
        Label hexLabel;
        VisualElement engineSection;
        VisualElement maneuverSection;
        VisualElement chargeSection;
        Slider chargeSlider;
        Label chargeValue;
        VisualElement flightSection;
        Toggle flightToggle;
        float shownCharge = float.NaN;
        Color shownPaint = Color.clear;

        /// <summary>Connects the panel to the Showcase it controls and lays out its sections.</summary>
        public void Bind(Showcase bound)
        {
            showcase = bound;
            if (document == null) document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;

            // Re-enabling the Showcase alone leaves the document and its callbacks in place.
            if (side == null || !root.Contains(turntableToggle)) BuildControls(root);
            ShowSections();
            Refresh();
        }

        void BuildControls(VisualElement root)
        {
            side?.Release();
            swatches.Clear();

            modelSection = root.Q("modelSection");
            modelField = root.Q<DropdownField>("modelField");
            viewHeading = root.Q<Label>("viewHeading");
            turntableToggle = root.Q<Toggle>("turntableToggle");
            pointsSection = root.Q("pointsSection");
            pointsToggle = root.Q<Toggle>("pointsToggle");
            colorSection = root.Q("colorSection");
            pickerBox = root.Q("pickerBox");
            hexLabel = root.Q<Label>("hexLabel");
            engineSection = root.Q("engineSection");
            maneuverSection = root.Q("maneuverSection");
            chargeSection = root.Q("chargeSection");
            chargeSlider = root.Q<Slider>("chargeSlider");
            chargeValue = root.Q<Label>("chargeValue");
            flightSection = root.Q("flightSection");
            flightToggle = root.Q<Toggle>("flightToggle");

            // The markers lie under the panel, over the view.
            markers = new ShowcaseMarkers();
            root.Q("showcaseRoot").Insert(0, markers);

            root.Q<Button>("topButton").clicked += () => showcase.ShowView(ShowcaseView.Top);
            root.Q<Button>("sideButton").clicked += () => showcase.ShowView(ShowcaseView.Side);
            root.Q<Button>("frontButton").clicked += () => showcase.ShowView(ShowcaseView.Front);
            root.Q<Button>("rearButton").clicked += () => showcase.ShowView(ShowcaseView.Rear);
            root.Q<Button>("threeQuarterButton").clicked += () => showcase.ShowView(ShowcaseView.ThreeQuarter);
            turntableToggle.RegisterValueChangedCallback(e => showcase.Turntable = e.newValue);
            pointsToggle.RegisterValueChangedCallback(_ => ShowPoints());
            chargeSlider.RegisterValueChangedCallback(e => SetCharge(e.newValue));
            flightToggle.RegisterValueChangedCallback(e => showcase.SetFlying(e.newValue));

            BuildModels();
            BuildAntialiasing(root.Q<DropdownField>("antialiasingField"));
            BuildSwatches(root.Q("swatches"));
            VisualElement engine = root.Q("engineButtons");
            engineButtons[0] = AddButton(engine, "Burning", () => showcase.SetBurning(true));
            engineButtons[1] = AddButton(engine, "Off", () => showcase.SetBurning(false));
            VisualElement maneuver = root.Q("maneuverButtons");
            for (int i = 0; i < Pushes.Length; i++)
            {
                DartThrust thrust = Pushes[i];
                maneuverButtons[i] = AddButton(maneuver, ManeuverNames[i], () => showcase.Fire(thrust));
            }
            side = new SidePanel(root);
            new MenuTooltip(root);

            // It starts slid away, the model in full view.
            side.SetExpanded(false);
        }

        void OnDestroy()
        {
            side?.Release();
            side = null;
        }

        // ------------------------------------------------------------------ input

        /// <summary>True while the pointer is over the panel: its presses and wheel are the panel's.</summary>
        public bool IsPointerOver() => side != null && side.IsPointerOver();

        /// <summary>Takes the keyboard away from the panel. A value being typed is applied first.</summary>
        public void Blur()
        {
            side?.Blur();
        }

        // ------------------------------------------------------------------ the model

        void BuildModels()
        {
            var names = new List<string>();
            foreach (ShowcaseModel model in showcase.Models)
                names.Add(model.Name);
            modelField.choices = names;
            modelField.RegisterValueChangedCallback(_ =>
            {
                if (modelField.index < 0 || modelField.index == showcase.Shown) return;
                showcase.ShowModel(modelField.index);
                ShowSections();
            });
        }

        // Starts from the scene's own setting; a choice lasts for this run.
        void BuildAntialiasing(DropdownField field)
        {
            field.choices = new List<string>(SmoothingNames);
            int current = System.Array.IndexOf(Smoothings, showcase.Antialiasing);
            field.SetValueWithoutNotify(SmoothingNames[current >= 0 ? current : 0]);
            field.RegisterValueChangedCallback(_ =>
            {
                if (field.index >= 0) showcase.Antialiasing = Smoothings[field.index];
            });
        }

        // Shows the sections of what the model offers, and none of what it does not.
        void ShowSections()
        {
            bool picking = showcase.Models.Count > 1;
            Show(modelSection, picking);
            viewHeading.EnableInClassList(FirstHeadingClass, !picking);
            if (picking && showcase.Shown >= 0) modelField.SetValueWithoutNotify(modelField.choices[showcase.Shown]);

            INamedPoints points = showcase.Points;
            Show(pointsSection, points != null && points.PointCount > 0);
            Show(colorSection, showcase.Paint != null);
            Show(engineSection, showcase.CanFly);
            Show(maneuverSection, showcase.CanFly);
            Show(chargeSection, showcase.Charge != null);
            Show(flightSection, showcase.CanFly);

            ClosePicker();
            shownCharge = float.NaN;
            shownPaint = Color.clear;
            ShowPoints();
        }

        static void Show(VisualElement element, bool shown)
        {
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void ShowPoints()
        {
            INamedPoints points = showcase.Points;
            bool shown = pointsToggle.value && points != null && points.PointCount > 0;
            markers.ShowPointsOf(shown ? points : null);
            if (shown) markers.Place(showcase.Camera);
        }

        // ------------------------------------------------------------------ the model's actions

        void BuildSwatches(VisualElement parent)
        {
            var palette = new VisualElement();
            palette.AddToClassList("side-panel__row");
            foreach (Faction owner in Owners)
            {
                Color color = Palette.OwnColor(owner);
                var swatch = new Button(() => SetPaint(color));
                swatch.AddToClassList("color-picker__swatch");
                swatch.style.backgroundColor = color;
                palette.Add(swatch);
                swatches.Add(swatch);
            }

            // Any other color, from the picker under it.
            var other = new VisualElement();
            other.AddToClassList("side-panel__row");
            otherSwatch = new Button(TogglePicker);
            otherSwatch.AddToClassList("color-picker__swatch");
            var otherLabel = new Label("Any color");
            otherLabel.AddToClassList("side-panel__label");
            other.Add(otherSwatch);
            other.Add(otherLabel);

            parent.Add(palette);
            parent.Add(other);

            picker = new ColorPicker();
            picker.Picked += SetPaint;
            pickerBox.Insert(0, picker);
            ClosePicker();
        }

        void TogglePicker()
        {
            bool open = pickerBox.style.display == DisplayStyle.None;
            Show(pickerBox, open);
            otherSwatch.EnableInClassList(OpenClass, open);
            if (open && showcase.Paint != null) picker.Show(showcase.Paint.Paint);
        }

        void ClosePicker()
        {
            Show(pickerBox, false);
            otherSwatch.RemoveFromClassList(OpenClass);
        }

        void SetPaint(Color color)
        {
            if (showcase.Paint == null) return;
            color.a = 1f;
            showcase.Paint.Paint = color;
        }

        static Button AddButton(VisualElement parent, string name, System.Action action)
        {
            var button = new Button(action) { text = name };
            button.AddToClassList("side-panel__button");
            parent.Add(button);
            return button;
        }

        void SetCharge(float charge)
        {
            if (showcase.Charge != null) showcase.Charge.Charge = charge;
        }

        // ------------------------------------------------------------------ showing the state

        /// <summary>Shows the Showcase and its model as they are now. Called every frame by the Showcase.</summary>
        public void Refresh()
        {
            if (showcase == null) return;

            bool flying = showcase.Flying;
            turntableToggle.SetValueWithoutNotify(showcase.Turntable);
            flightToggle.SetValueWithoutNotify(flying);

            if (showcase.Paint != null) ShowPaint(showcase.Paint.Paint);

            if (showcase.CanFly)
            {
                DartThrust thrust = showcase.Drive.Thrust;
                bool burning = flying ? thrust.Main > 0 : showcase.Burning;
                engineButtons[0].EnableInClassList(OnClass, burning);
                engineButtons[1].EnableInClassList(OnClass, !burning);
                engineSection.SetEnabled(!flying);
                maneuverSection.SetEnabled(!flying);
                for (int i = 0; i < Pushes.Length; i++)
                {
                    DartThrust push = Pushes[i];
                    bool lit = push.Lift * thrust.Lift + push.Roll * thrust.Roll + push.Pitch * thrust.Pitch > 0;
                    maneuverButtons[i].EnableInClassList(OnClass, lit);
                }
            }

            if (showcase.Charge != null)
            {
                float charge = showcase.Charge.Charge;
                if (charge != shownCharge)
                {
                    shownCharge = charge;
                    chargeSlider.SetValueWithoutNotify(charge);
                    chargeValue.text = Mathf.RoundToInt(charge * 100f).ToString(CultureInfo.InvariantCulture) + "%";
                }
            }

            if (pointsToggle.value && showcase.Points != null) markers.Place(showcase.Camera);
        }

        // The palette's swatch of the color, or the one for any other, is lit.
        void ShowPaint(Color paint)
        {
            if (paint == shownPaint) return;
            shownPaint = paint;

            bool own = false;
            for (int i = 0; i < swatches.Count; i++)
            {
                bool chosen = Same(Palette.OwnColor(Owners[i]), paint);
                swatches[i].EnableInClassList(ChosenClass, chosen);
                own |= chosen;
            }

            otherSwatch.style.backgroundColor = paint;
            otherSwatch.EnableInClassList(ChosenClass, !own);
            hexLabel.text = "#" + ColorUtility.ToHtmlStringRGB(paint);
        }

        static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;
        }
    }
}
