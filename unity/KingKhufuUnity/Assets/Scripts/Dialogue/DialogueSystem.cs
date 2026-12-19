using System;
using System.Collections;
using KingKhufu.Data;
using KingKhufu.UI;
using KingKhufu.World;
using UnityEngine;
using UnityEngine.UI;

namespace KingKhufu.Dialogue
{
    public sealed class DialogueSystem : MonoBehaviour
    {
        private GameData data;
        private GameObject panel;
        private Image portrait;
        private Text speakerText;
        private Text bodyText;
        private RectTransform mouth;
        private RectTransform leftLid;
        private RectTransform rightLid;
        private Transform choicesRoot;
        private AudioSource voiceSource;
        private HeroRig rig;
        private Coroutine routine;
        private Action<int> onChoice;
        private bool skipRequested;

        public void Init(GameData gameData, Transform canvas, Font font)
        {
            data = gameData;
            voiceSource = gameObject.AddComponent<AudioSource>();
            panel = UiFactory.Panel(canvas, "DialoguePanel", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.48f), new Color(0.03f, 0.05f, 0.10f, 0.94f));
            portrait = UiFactory.Image(panel.transform, "Portrait", new Vector2(0.68f, 0.05f), new Vector2(0.97f, 0.95f), Color.white);
            portrait.preserveAspect = true;
            mouth = UiFactory.Image(portrait.transform, "MouthOverlay", new Vector2(0.42f, 0.38f), new Vector2(0.58f, 0.43f), new Color(0.25f, 0.05f, 0.04f, 0.85f)).rectTransform;
            leftLid = UiFactory.Image(portrait.transform, "LeftEyelid", new Vector2(0.30f, 0.66f), new Vector2(0.44f, 0.675f), new Color(0.45f, 0.28f, 0.16f, 0.9f)).rectTransform;
            rightLid = UiFactory.Image(portrait.transform, "RightEyelid", new Vector2(0.56f, 0.66f), new Vector2(0.70f, 0.675f), new Color(0.45f, 0.28f, 0.16f, 0.9f)).rectTransform;
            speakerText = UiFactory.Text(panel.transform, "Speaker", string.Empty, font, 30, new Vector2(0.04f, 0.78f), new Vector2(0.64f, 0.96f), new Color(1f, 0.78f, 0.25f));
            bodyText = UiFactory.Text(panel.transform, "Body", string.Empty, font, 26, new Vector2(0.04f, 0.42f), new Vector2(0.64f, 0.78f), Color.white);
            choicesRoot = UiFactory.Panel(panel.transform, "Choices", new Vector2(0.04f, 0.05f), new Vector2(0.64f, 0.40f), Color.clear).transform;
            UiFactory.Button(panel.transform, "تخطي", font, new Vector2(0.04f, 0.86f), new Vector2(0.16f, 0.97f), () => skipRequested = true);
            panel.SetActive(false);
        }

        public void Play(string lineId, HeroRig heroRig, Action<int> choiceCallback)
        {
            DialogueLine line = data.Line(lineId);
            rig = heroRig; onChoice = choiceCallback; skipRequested = false;
            panel.SetActive(true);
            portrait.sprite = AssetReplacementRegistry.Portrait(line.heroId);
            speakerText.text = ArabicText.Shape(data.Hero(line.heroId).nameAr);
            bodyText.text = ArabicText.Shape(line.textAr);
            if (rig != null) rig.SetExpression(line.expression);
            ClearChoices();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(PlayRoutine(line));
        }

        private IEnumerator PlayRoutine(DialogueLine line)
        {
            AudioClip clip = AssetReplacementRegistry.VoiceClip(line.id);
            float duration = clip != null ? clip.length : Mathf.Clamp(line.textAr.Length * 0.075f, 2.2f, 7f);
            if (clip != null) { voiceSource.clip = clip; voiceSource.Play(); }
            float elapsed = 0f;
            var samples = new float[256];
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.deltaTime;
                float amplitude;
                if (clip != null && voiceSource.isPlaying)
                {
                    voiceSource.GetOutputData(samples, 0);
                    float sum = 0f; foreach (float sample in samples) sum += Mathf.Abs(sample);
                    amplitude = Mathf.Clamp01(sum / samples.Length * 7f);
                }
                else
                {
                    // Timed syllable fallback when no licensed voice clip is installed.
                    amplitude = Mathf.Clamp01(0.25f + 0.75f * Mathf.Abs(Mathf.Sin(elapsed * 11f)) * (0.55f + 0.45f * Mathf.Sin(elapsed * 2.7f)));
                }
                SetMouth(amplitude);
                float blink = Mathf.Repeat(elapsed, 3.4f) < 0.12f ? 1f : 0f;
                SetLids(blink);
                yield return null;
            }
            voiceSource.Stop(); SetMouth(0f); SetLids(0f);
            ShowChoices(line);
        }

        private void ShowChoices(DialogueLine line)
        {
            ClearChoices();
            if (line.choices == null || line.choices.Count == 0)
            {
                AddChoice("متابعة", 0, 0, 1);
                return;
            }
            for (int i = 0; i < line.choices.Count; i++) AddChoice(line.choices[i], i, i, line.choices.Count);
        }
        private void AddChoice(string label, int choiceIndex, int slot, int count)
        {
            float height = 1f / Mathf.Max(1, count);
            float top = 1f - slot * height;
            UiFactory.Button(choicesRoot, label, speakerText.font, new Vector2(0f, top - height + 0.03f), new Vector2(1f, top - 0.03f), () =>
            {
                panel.SetActive(false);
                onChoice?.Invoke(choiceIndex);
            });
        }
        private void ClearChoices()
        {
            for (int i = choicesRoot.childCount - 1; i >= 0; i--) Destroy(choicesRoot.GetChild(i).gameObject);
        }
        private void SetMouth(float amount)
        {
            if (mouth != null) mouth.localScale = new Vector3(1f, 0.35f + amount * 1.8f, 1f);
            if (rig != null) rig.SetMouthOpen(amount);
        }
        private void SetLids(float amount)
        {
            if (leftLid != null) leftLid.localScale = new Vector3(1f, 1f + amount * 5f, 1f);
            if (rightLid != null) rightLid.localScale = new Vector3(1f, 1f + amount * 5f, 1f);
        }
        public void Hide() { if (panel != null) panel.SetActive(false); if (voiceSource != null) voiceSource.Stop(); }
    }
}
