using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CurtainCall.Clap.Editor
{
    /// <summary>
    /// 메뉴 한 번으로 MicLevelMeter 프리팹과 Calibration 씬 만들기.
    /// 화면 배치, 컴포넌트 연결까지 해 둠. 모양은 만든 뒤 에디터에서 자유롭게 고쳐도 됨.
    /// </summary>
    static class ClapUiBuilder
    {
        const string PrefabPath = "Assets/Level/UI/MicLevelMeter.prefab";
        const string ScenePath = "Assets/Level/Scenes/" + ClapCalibration.SceneName + ".unity";

        static Font font;

        [MenuItem("Tools/Curtain Call/박수 캘리브레이션 화면 만들기")]
        static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if ((File.Exists(PrefabPath) || File.Exists(ScenePath)) &&
                !EditorUtility.DisplayDialog("이미 있음",
                    $"아래 파일이 이미 있습니다. 새로 만들어 덮어쓸까요?\n{PrefabPath}\n{ScenePath}",
                    "덮어쓰기", "취소"))
                return;

            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Mona12.ttf"); // 기본 글꼴은 웹에서 한글이 안 보임
            var meterPrefab = BuildMeterPrefab();
            BuildScene(meterPrefab);
            Debug.Log($"[Clap] 만들기 완료: {PrefabPath}, {ScenePath}. Build Settings에 {ClapCalibration.SceneName} 씬을 추가해 주세요.");
        }

        // ---------- 레벨 미터 프리팹 ----------

        static GameObject BuildMeterPrefab()
        {
            var root = new GameObject("MicLevelMeter", typeof(RectTransform), typeof(Image), typeof(MicLevelMeter));
            ((RectTransform)root.transform).sizeDelta = new Vector2(900f, 36f);
            root.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.12f, 1f);

            var fill = NewImage("Fill", root.transform, new Color(0.3f, 0.85f, 0.4f));
            Stretch(fill.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f));

            var noise = NewImage("NoiseMarker", root.transform, new Color(0.3f, 0.8f, 1f));
            Marker(noise.rectTransform);

            var threshold = NewImage("ThresholdMarker", root.transform, new Color(1f, 0.85f, 0.2f));
            Marker(threshold.rectTransform);

            var meter = new SerializedObject(root.GetComponent<MicLevelMeter>());
            meter.FindProperty("fill").objectReferenceValue = fill.rectTransform;
            meter.FindProperty("fillGraphic").objectReferenceValue = fill;
            meter.FindProperty("noiseMarker").objectReferenceValue = noise.rectTransform;
            meter.FindProperty("thresholdMarker").objectReferenceValue = threshold.rectTransform;
            meter.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void Marker(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.offsetMin = new Vector2(-2f, -8f);
            rt.offsetMax = new Vector2(2f, 8f);
        }

        // ---------- 캘리브레이션 씬 ----------

        static void BuildScene(GameObject meterPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 카메라, EventSystem은 넣지 않음. 다른 씬 위에 겹쳐 열 때 두 개가 되지 않게 함
            // (EventSystem은 없으면 컨트롤러가 실행 중에 만듦)
            var canvasGo = new GameObject("CalibrationCanvas", typeof(RectTransform), typeof(Canvas),
                                          typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // 다른 화면보다 위
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 화면 전체를 덮어 뒤쪽 UI 클릭을 막는 배경
            var background = NewImage("Background", canvasGo.transform, new Color(0f, 0f, 0f, 0.9f));
            Stretch(background.rectTransform, Vector2.zero, Vector2.one);

            var title = NewText("Title", canvasGo.transform, new Vector2(0f, 300f), new Vector2(1600f, 100f), 64, FontStyle.Bold);
            var progress = NewText("Progress", canvasGo.transform, new Vector2(0f, 170f), new Vector2(1600f, 110f), 80, FontStyle.Bold);
            var body = NewText("Body", canvasGo.transform, new Vector2(0f, 40f), new Vector2(1600f, 140f), 36, FontStyle.Normal);

            var meterGo = (GameObject)PrefabUtility.InstantiatePrefab(meterPrefab, canvasGo.transform);
            var meterRt = (RectTransform)meterGo.transform;
            meterRt.anchoredPosition = new Vector2(0f, -110f);
            var meter = meterGo.GetComponent<MicLevelMeter>();
            meter.ReadFromDetector = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(meter);

            var primary = NewButton("PrimaryButton", canvasGo.transform, new Vector2(-220f, -250f), new Vector2(400f, 84f), "확인");
            var secondary = NewButton("SecondaryButton", canvasGo.transform, new Vector2(220f, -250f), new Vector2(400f, 84f), "다시");
            var keyboard = NewButton("KeyboardButton", canvasGo.transform, new Vector2(0f, -380f), new Vector2(460f, 68f), "Space로 플레이 (Tab)");

            var controllerGo = new GameObject("CalibrationController", typeof(CalibrationController));
            var controller = new SerializedObject(controllerGo.GetComponent<CalibrationController>());
            controller.FindProperty("titleText").objectReferenceValue = title;
            controller.FindProperty("bodyText").objectReferenceValue = body;
            controller.FindProperty("progressText").objectReferenceValue = progress;
            controller.FindProperty("meter").objectReferenceValue = meter;
            controller.FindProperty("primaryButton").objectReferenceValue = primary;
            controller.FindProperty("secondaryButton").objectReferenceValue = secondary;
            controller.FindProperty("keyboardButton").objectReferenceValue = keyboard;
            controller.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------- 부품 ----------

        static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        static Text NewText(string name, Transform parent, Vector2 position, Vector2 size, int fontSize, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static Button NewButton(string name, Transform parent, Vector2 position, Vector2 size, string label)
        {
            var image = NewImage(name, parent, new Color(0.25f, 0.25f, 0.3f));
            var rt = image.rectTransform;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // 키보드로 버튼 이동 끄기 (Enter, Tab은 컨트롤러가 처리)

            var text = NewText("Label", image.transform, Vector2.zero, Vector2.zero, 32, FontStyle.Normal);
            Stretch(text.rectTransform, Vector2.zero, Vector2.one);
            text.text = label;
            return button;
        }

        static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
