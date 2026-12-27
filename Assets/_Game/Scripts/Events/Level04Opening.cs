using System.Collections;
using System.Linq;
using BullyingGame.Audio;
using BullyingGame.Core;
using BullyingGame.Interaction;
using BullyingGame.LevelOne;
using BullyingGame.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnseenSide.Cutscenes;

namespace BullyingGame.Events
{
    [DefaultExecutionOrder(-80)]
    internal sealed class Level04Opening : MonoBehaviour
    {
        internal enum Part { Corridor, Door, Greeting }
        private LevelOneView view;
        private Level04Procession cast;
        private Level04OpeningProps props;
        private CinemachineCamera shot, gameplay;
        private PlayableDirector director;
        private AudioSource voice, steps;
        private Transform rig;
        private SwingDoor door;
        private Canvas controls;
        private bool skip, following, inserting;
        private Part part;
        private float progress, insert;
        private int line = -1;
        private string speaker;
        private TimelineClip[] cues;
        private TMP_Text prompt;
        private CanvasGroup location;
        private int teacherIdle;
        private PrologueDialoguePanel subtitles;
        private Canvas subtitleCanvas;

        internal void Prepare(LevelOneView screen, Transform[] group, Transform raka, CinemachineCamera gameplayCamera)
        {
            view = screen;
            gameplay = gameplayCamera;
            rig = new GameObject("CH4 - Berani Bercerita").transform;
            rig.SetParent(transform, false);
            cast = new Level04Procession(group, raka);
            props = new Level04OpeningProps(cast, rig);
            foreach (var candidate in SwingDoor.ActiveDoors)
                if ((candidate.InteractionPosition - new Vector3(49.44f, 2.30f, -1.39f)).sqrMagnitude < 1)
                    door = candidate;
            var cam = new GameObject("CM - Berani Bercerita");
            cam.transform.SetParent(rig, false);
            shot = cam.AddComponent<CinemachineCamera>();
            shot.Priority = 4500;
            TrackWalk(0);
            director = rig.gameObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            voice = rig.gameObject.AddComponent<AudioSource>();
            steps = rig.gameObject.AddComponent<AudioSource>();
            steps.playOnAwake = voice.playOnAwake = false;
            steps.volume = .22f;
            subtitles = Instantiate(Resources.Load<PrologueDialoguePanel>("CutsceneDialogueCanvas"), rig);
            subtitles.Hide();
            subtitleCanvas = subtitles.GetComponent<Canvas>();
            BuildControls();
        }

        private void BuildControls()
        {
            var overlay = new GameObject("Lewati adegan", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(rig, false);
            controls = overlay.GetComponent<Canvas>();
            controls.renderMode = RenderMode.ScreenSpaceOverlay;
            controls.sortingOrder = 201;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var rect = StoryOverlay.Rect(overlay.transform, "Lewati", new Vector2(-187,-64), new Vector2(314,60));
            rect.anchorMin = rect.anchorMax = Vector2.one;
            var bg = rect.gameObject.AddComponent<Level04PhonePanel>();
            bg.color = new Color32(20,43,78,215);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => skip = true);
            prompt = StoryOverlay.Text(rect, "Petunjuk", "", Vector2.zero, rect.sizeDelta, 28);
            var art = Level03PresentationAssets.Load();
            if (art && art.ObjectiveFont) prompt.font = art.ObjectiveFont;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.color = Level04PhoneView.Gold;
            var place = StoryOverlay.Rect(overlay.transform, "Lokasi", new Vector2(303,112), new Vector2(490,80));
            place.anchorMin = place.anchorMax = Vector2.zero;
            location = place.gameObject.AddComponent<CanvasGroup>();
            location.blocksRaycasts = false;
            place.gameObject.AddComponent<Level04PhonePanel>().color = new Color32(14,35,66,250);
            var label = StoryOverlay.Text(place, "Kantor guru", "Koridor kantor guru", Vector2.zero, place.sizeDelta, 41);
            if (art && art.SpeakerFont) label.font = art.SpeakerFont;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Level04PhoneView.Gold;
            controls.enabled = false;
        }

        internal IEnumerator Play(Part segment, TimelineAsset timeline)
        {
            part = segment;
            if (part == Part.Greeting)
                teacherIdle = cast.Teacher.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).fullPathHash;
            location.gameObject.SetActive(part == Part.Corridor);
            cues = null;
            voice.volume = part == Part.Corridor ? 1 : .45f;
            Cinematics.CutsceneControls.OwnControls = director;
            if (timeline)
            {
                director.playableAsset = timeline;
                foreach (var track in timeline.GetOutputTracks())
                {
                    if (track is PrologueDialogueTrack)
                    {
                        director.SetGenericBinding(track, subtitles);
                        cues = track.GetClips().OrderBy(c => c.start).ToArray();
                    }
                    else if (track is AudioTrack)
                        director.SetGenericBinding(track, track.name == "Langkah" ? steps : voice);
                }
            }
            skip = false;
            line = -1;
            speaker = "";
            shot.enabled = true;
            shot.PreviousStateIsValid = false;
            subtitles.Hide();
            StoryMusic.SetTheme(StoryMusic.Theme.Calm);
            float held = 0;
            bool armed = false;
            string skipHint = $"Tahan [{StoryInput.TalkKey}]   Lewati";
            prompt.text = skipHint;
            if (timeline && cues != null && cues.Length >= (segment == Part.Corridor ? 9 : segment == Part.Door ? 3 : 1))
            {
                director.time = 0;
                director.Play();
                var duration = timeline.duration;
                while (director.playableGraph.IsValid() && director.time < duration - .005 && !skip)
                {
                    bool paused = GameStateManager.Instance?.CurrentState == GameState.Paused;
                    controls.enabled = !paused;
                    subtitleCanvas.enabled = !paused;
                    if (paused)
                    {
                        if (director.state == PlayState.Playing) director.Pause();
                        yield return null;
                        continue;
                    }
                    if (director.state == PlayState.Paused) director.Resume();
                    if (!StoryInput.Talk.IsPressed()) { armed = true; held = 0; }
                    else if (armed) held += Time.deltaTime;
                    if (held > .08f) prompt.text = $"Lewati   {Mathf.Min(100, Mathf.RoundToInt(held * 125))}%";
                    else prompt.text = skipHint;
                    if (held > .8f) break;
                    Sample((float)director.time);
                    yield return null;
                }
            }
            else Debug.LogError("Timeline pembukaan CH4 tidak lengkap: " + segment, this);

            director.Stop();
            subtitles.Hide();
            if (timeline)
                foreach (var track in timeline.GetOutputTracks()) director.ClearGenericBinding(track);
            controls.enabled = false;
            view.HideModal();
            if (part == Part.Corridor)
            {
                cast.Approach(8);
                props.Lift = 1;
                inserting = true;
                insert = 1;
                cast.Converse("Aji", true);
            }
            else if (part == Part.Door)
            {
                props.Lift = 0;
                OpenDoor();
                cast.GiveControl();
                following = true;
                var orbit = gameplay.GetComponent<CinemachineOrbitalFollow>();
                if (orbit) orbit.HorizontalAxis.Value = 88;
                gameplay.PreviousStateIsValid = false;
                shot.enabled = false;
                StoryMusic.SetTheme(StoryMusic.Theme.Home);
            }
            else
            {
                cast.Teacher.GetComponentInChildren<Animator>().CrossFadeInFixedTime(teacherIdle, .2f);
                props = null;
                rig.gameObject.SetActive(false);
                shot.enabled = false;
                StoryMusic.SetTheme(StoryMusic.Theme.Home);
            }
        }

        private void OpenDoor()
        {
            if (door && !door.IsOpeningOrOpen) door.Open();
        }

        private void Sample(float time)
        {
            int current = -1;
            for (int i = 0; i < cues.Length; i++)
                if (time >= cues[i].start) current = i;
            if (current >= 0 && current != line)
            {
                line = current;
                var dialogue = (PrologueDialogueClip)cues[line].asset;
                speaker = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(dialogue.speaker.ToLowerInvariant());
                if (part == Part.Greeting)
                    cast.Teacher.GetComponentInChildren<Animator>().CrossFadeInFixedTime("Base Layer.Talking", .2f);
                voice.volume = speaker switch { "Bima" or "Fatimah" => 1f, "Aji" => .52f, _ => .4f };
            }
            progress = current < 0 ? 0 : Mathf.Clamp01((time - (float)cues[current].start) / (float)cues[current].duration);
            if (part == Part.Greeting)
            {
                props.Greet = Mathf.SmoothStep(0,1,time / .86f);
                var teacher = cast.Teacher;
                var aim = Vector3.ProjectOnPlane(cast.Aji.position - teacher.position, Vector3.up);
                if (aim.sqrMagnitude > .01f)
                    teacher.rotation = Quaternion.RotateTowards(teacher.rotation, Quaternion.LookRotation(aim), 150 * Time.deltaTime);
                var focus = teacher.position + Vector3.up * (1.39f + props.Greet * .15f);
                Frame(focus + teacher.forward * (1.85f - progress * .28f) + teacher.right * .87f, focus, 42);
                return;
            }
            inserting = false;
            props.Reading = part == Part.Corridor && (line == 3 || line == 8);
            if (part == Part.Corridor)
            {
                location.alpha = Mathf.Clamp01(Mathf.Min(time * 2, (4 - time) * 2));
                if (time < 7)
                {
                    cast.Approach(time);
                    TrackWalk(time);
                    return;
                }
                float lift = time - (float)cues[3].start;
                props.Lift = Mathf.SmoothStep(0,1,(lift + .9f) / 1.2f);
                if (line == 8 && progress > .74f)
                {
                    inserting = true;
                    insert = Mathf.SmoothStep(0,1,(progress - .74f) / .26f);
                }
            }
            else
            {
                props.Lift = 1 - Mathf.SmoothStep(0,1,time / 1.1f);
                if (line == 2 && progress > .35f)
                {
                    cast.FaceDoor(Mathf.SmoothStep(0,1,(progress-.35f)*1.7f));
                    OpenDoor();
                    Frame(new Vector3(44.35f,2.24f,-2.85f),new Vector3(48.2f,1.34f,-1.9f),48);
                    return;
                }
            }
            cast.Converse(speaker, props.Lift > .1f);
            ConversationShot();
        }

        private void TrackWalk(float time)
        {
            var focus = cast.Aji.position - Vector3.forward * 1.28f + Vector3.up * 1.03f;
            if (time < 3.35f)
                Frame(focus + new Vector3(-2.2f, 3.8f - time * .54f, 6.9f - time * .5f), focus, 46);
            else
                Frame(focus + new Vector3(-2.38f, .65f, 3.5f), focus, 49);
        }

        private void ConversationShot()
        {
            var actor = cast.Speaker(speaker);
            var focus = actor.position + Vector3.up * (speaker == "Fatimah" ? 1.47f : speaker == "Aji" ? 1.26f : 1.36f);
            Vector3 offset = speaker switch
            {
                "Bima" => new Vector3(.05f,.21f,2.22f),
                "Fatimah" => new Vector3(1.55f,.25f,1.48f),
                "Radit" => new Vector3(-.43f,.20f,2.1f),
                "Raka" => new Vector3(-.22f,.22f,2.07f),
                _ => new Vector3(-.04f,.21f,-2.08f)
            };
            if (speaker == "Aji" && part == Part.Corridor && line == 5)
                offset = new Vector3(1.94f,.15f,-.84f);
            Frame(focus + offset * (1 - .055f * progress),focus, 42);
        }

        private void Frame(Vector3 from, Vector3 target, float fov)
        {
            shot.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
            shot.Lens.FieldOfView = fov;
            shot.Lens.NearClipPlane = .025f;
        }

        private void Update()
        {
            if (!following || GameStateManager.Instance?.CurrentState == GameState.Paused) return;
            cast.FollowInside();
        }

        private void LateUpdate()
        {
            if (props == null) return;
            props.Pose();
            if (!inserting || !shot.enabled) return;
            var phone = props.Phone;
            Frame(phone.position - phone.forward * Mathf.Lerp(.52f,.225f,insert) + phone.right * .025f,
                phone.position, 43);
        }

        internal void Finish()
        {
            following = false;
            cast?.Restore();
            cast = null;
        }

        private void OnDestroy()
        {
            Finish();
            if (rig) Destroy(rig.gameObject);
        }
    }
}
