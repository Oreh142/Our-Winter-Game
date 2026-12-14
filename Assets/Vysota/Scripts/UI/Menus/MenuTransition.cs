using System;
using LitMotion;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    internal sealed class MenuTransition
    {
        MotionHandle animation;
        MenuScreen outgoing;
        internal bool Busy { get; private set; }
        static MenuMotion Config => GameConfig.Active.Menu;

        internal void Stop()
        {
            animation.TryCancel();
            Busy = false;
            outgoing?.Dispose();
            outgoing = null;
        }

        void Play(float duration, Action<float> sample, Action done)
        {
            Busy = true;
            sample(0);
            animation = LMotion.Create(0f, 1f, duration)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    Busy = false;
                    outgoing?.Dispose();
                    outgoing = null;
                    done();
                }).Bind(sample);
        }

        internal void Fade(MenuScreen target, Action done)
        {
            Play(Config.Fade, t => target.Group.alpha = Mathf.SmoothStep(0, 1, t), done);
        }

        // The next hand unfolds from a single stack. Its hit targets stay disabled
        // until each card has reached the position assigned by DeckView.
        internal void Deal(MenuScreen parent, MenuScreen child, bool opening, Action done)
        {
            outgoing = opening ? null : child;
            var cards = ((DeckView)child.Screen).Cards;
            var positions = System.Array.ConvertAll(cards, card => card.Position);
            Play(Config.Deal, time =>
            {
                float t = opening ? time : 1 - time;
                float spread = 1 - Mathf.Pow(1 - t, 3);
                parent.Group.alpha = 1 - Mathf.SmoothStep(0, 1, t * 1.8f);
                child.Group.alpha = Mathf.SmoothStep(0, 1, t * 1.7f);
                for (int i = 0; i < cards.Length; i++)
                {
                    var rect = (RectTransform)cards[i].transform;
                    rect.anchoredPosition = Vector2.Lerp(Vector2.down * 105, positions[i], spread);
                    rect.localScale = Vector3.one * Mathf.Lerp(.72f, 1, spread);
                }
            }, () =>
            {
                if (opening) parent.Show(false);
                done();
            });
        }

        internal void Launch(PolaroidButton card, MenuScreen parent, Action start)
        {
            card.Fly(true);
            var face = card.Face;
            var position = face.anchoredPosition;
            var scale = face.localScale;
            Play(Config.Launch, t =>
            {
                face.anchoredPosition = position + Vector2.up * (80 * t);
                face.localScale = scale * (1 + t * .32f);
                parent.Group.alpha = 1 - t * t;
            }, start);
        }

        internal void Flip(PolaroidButton card, CanvasGroup fan, MenuScreen section, bool opening, Action done)
        {
            outgoing = opening ? null : section;
            card.Fly(true);
            var face = card.Face;
            var panel = section.Screen.Panel.rectTransform;
            var veil = section.Screen.GetComponent<Image>();
            var tint = veil.color;
            var start = opening ? face.anchoredPosition : Vector2.up * Config.Lift;
            var scale = opening ? face.localScale.x : Config.Zoom;
            float edgeHeight = card.Face.rect.width * 1.6f * card.transform.lossyScale.x / panel.parent.lossyScale.x;
            float tilt = opening ? Mathf.DeltaAngle(0, face.localEulerAngles.z) : 0;
            // Match the projected edges as the photograph turns over. Only the paper
            // rotates, never the full-screen raycast blocker or the backdrop.
            Play(opening ? Config.Open : Config.Return, time =>
            {
                float t = Mathf.SmoothStep(0, 1, opening ? time : 1 - time);
                float travel = Mathf.SmoothStep(0, 1, Mathf.Min(1, t * 2));
                bool front = t < .5f;
                fan.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, .92f, t));
                face.gameObject.SetActive(front);
                panel.gameObject.SetActive(!front);
                veil.color = new Color(tint.r, tint.g, tint.b, tint.a * t);
                if (front)
                {
                    face.anchoredPosition = Vector2.Lerp(start, -card.Position, travel);
                    face.localScale = Vector3.one * Mathf.Lerp(scale, 1.6f, travel);
                    face.localRotation = Quaternion.AngleAxis(90 * Mathf.Pow(t * 2, 2), Vector3.up)
                        * Quaternion.AngleAxis(Mathf.Lerp(tilt, -90, travel), Vector3.forward);
                }
                else
                {
                    float unroll = (t - .5f) * 2;
                    panel.localRotation = Quaternion.AngleAxis(-90 * (1 - unroll), Vector3.up);
                    panel.localScale = Vector3.one * Mathf.Lerp(edgeHeight / panel.sizeDelta.y, 1, unroll);
                }
            }, () =>
            {
                if (!opening) card.Fly(false);
                done();
            });
        }
    }
}
