using UnityEngine;

namespace Abyss.Player
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class KnightPlayerView : MonoBehaviour
    {
        const float FrameWidth = 128f;
        const float PixelsPerUnit = 32f;

        AbyssPlayer _player;
        Rigidbody2D _body;
        SpriteRenderer _renderer;
        Sprite[] _idle, _run, _jump, _clip;
        float _feetY;
        float _clipTime;

        public void Bind(AbyssPlayer player, Rigidbody2D body, float feetY, Sprite[] idle, Sprite[] run, Sprite[] jump)
        {
            _player = player;
            _body = body;
            _feetY = feetY;
            _idle = idle;
            _run = run;
            _jump = jump;
            _clip = idle;
            _renderer = GetComponent<SpriteRenderer>();
            _renderer.sortingOrder = 5;
            Show(_idle[0]);
        }

        void LateUpdate()
        {
            var clip = !_player.IsGrounded ? _jump : Mathf.Abs(_body.linearVelocityX) > .2f ? _run : _idle;
            if (_clip != clip)
            {
                _clip = clip;
                _clipTime = 0;
            }

            float framesPerSecond = clip == _run ? 16f : clip == _jump ? 10f : 5f;
            int frame = Mathf.FloorToInt(_clipTime * framesPerSecond);
            int index = clip == _jump ? Mathf.Min(frame, clip.Length - 1) : frame % clip.Length;
            Show(clip[index]);
            _clipTime += Time.deltaTime;
        }

        void Show(Sprite sprite)
        {
            if (_renderer.sprite == sprite && _renderer.flipX == (_player.Facing < 0))
                return;

            _renderer.sprite = sprite;
            _renderer.flipX = _player.Facing < 0;
            transform.localScale = Vector3.one * (sprite.pixelsPerUnit / PixelsPerUnit);

            // Restore the original frame origin so trimmed poses share a consistent foot position.
            float x = (sprite.rect.x % FrameWidth + sprite.pivot.x - FrameWidth * .5f) / PixelsPerUnit;
            float y = (sprite.rect.y + sprite.pivot.y) / PixelsPerUnit;
            transform.localPosition = new Vector3(x * _player.Facing, _feetY + y, 0);
        }
    }
}
