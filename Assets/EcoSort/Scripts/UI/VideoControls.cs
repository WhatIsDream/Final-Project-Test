using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EcoSort
{
    /// <summary>
    /// Play / Pause, Restart, a seek bar and the time for the classroom video.
    /// To add the video: select Props > VideoScreen in 01_Classroom and drag the .mp4 into the VideoPlayer's "Video Clip" field.
    /// </summary>
    public class VideoControls : MonoBehaviour
    {
        public VideoPlayer player;
        public Button playPauseButton;
        public TMP_Text playPauseLabel;
        public Button restartButton;
        public Slider progress;
        public TMP_Text timeText;
        [Tooltip("Shown on the screen while no video has been assigned.")]
        public GameObject noVideoMessage;

        SliderDragState drag;

        bool HasVideo => player != null &&
                         (player.source == VideoSource.VideoClip ? player.clip != null : !string.IsNullOrEmpty(player.url));

        void Awake()
        {
            if (playPauseButton != null) playPauseButton.onClick.AddListener(TogglePlay);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
            if (progress != null)
            {
                progress.minValue = 0f;
                progress.maxValue = 1f;
                progress.onValueChanged.AddListener(Seek);
                drag = progress.GetComponent<SliderDragState>();
            }
        }

        void Start()
        {
            if (noVideoMessage != null) noVideoMessage.SetActive(!HasVideo);
            if (HasVideo)
            {
                player.playOnAwake = false;
                player.Prepare(); // shows the first frame instead of a black screen
            }
            Refresh();
        }

        void Update()
        {
            Refresh();
        }

        public void TogglePlay()
        {
            if (!HasVideo) return;
            if (player.isPlaying) player.Pause();
            else player.Play();
        }

        public void Restart()
        {
            if (!HasVideo) return;
            player.time = 0;
            player.Play();
        }

        /// <summary>Called when the player moves the seek bar (our own updates use SetValueWithoutNotify).</summary>
        void Seek(float value)
        {
            double length = Length();
            if (!HasVideo || length <= 0 || !player.canSetTime) return;
            player.time = value * length;
        }

        void Refresh()
        {
            if (playPauseLabel != null)
                playPauseLabel.text = HasVideo && player.isPlaying ? "<b>Pause</b>" : "<b>Play</b>";

            double length = Length();
            double time = HasVideo ? player.time : 0;

            if (progress != null && (drag == null || !drag.IsDragging))
                progress.SetValueWithoutNotify(length > 0 ? (float)(time / length) : 0f);

            if (timeText != null)
                timeText.text = HasVideo ? $"{Format(time)} / {Format(length)}" : "No video yet";
        }

        double Length()
        {
            if (!HasVideo) return 0;
            if (player.length > 0) return player.length;
            return player.frameRate > 0 ? player.frameCount / player.frameRate : 0;
        }

        static string Format(double seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt((float)seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
