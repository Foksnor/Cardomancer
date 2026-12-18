using System.Collections.Generic;
using Godot;

namespace Cardomancer.Game;

/// <summary>Particle layer over the board: ink splats, crow feathers, dust and ash.</summary>
public partial class RoomFx : Control
{
    private enum Kind { InkDot, Feather, Dust, Spark }

    private sealed class Particle
    {
        public Kind Kind;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float MaxLife;
        public float Size;
        public float Spin;
        public float Angle;
        public Color Color;
    }

    private readonly List<Particle> _particles = new();
    private bool _dirty;

    public RoomFx()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(1280f, 412f);
    }

    public void Splat(Vector2 pos, Color color, int count = 12)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Nachtrit.Hash(i * 13 + (int)pos.X * 7) * Mathf.Tau;
            float speed = 40f + Nachtrit.Hash(i * 29 + 5) * 150f;
            _particles.Add(new Particle
            {
                Kind = i % 4 == 0 ? Kind.Spark : Kind.InkDot,
                Pos = pos,
                Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a) - 0.5f) * speed,
                Life = 0f,
                MaxLife = 0.35f + Nachtrit.Hash(i * 7) * 0.3f,
                Size = 1.6f + Nachtrit.Hash(i * 11) * 2.8f,
                Color = color
            });
        }
        _dirty = true;
    }

    public void Feathers(Vector2 pos, int count = 9)
    {
        for (int i = 0; i < count; i++)
        {
            float a = -Mathf.Pi * 0.5f + (Nachtrit.Hash(i * 19 + (int)pos.Y) - 0.5f) * 2.2f;
            float speed = 60f + Nachtrit.Hash(i * 31) * 120f;
            _particles.Add(new Particle
            {
                Kind = Kind.Feather,
                Pos = pos + new Vector2(Nachtrit.Jitter(i * 3, 12f), Nachtrit.Jitter(i * 5, 12f)),
                Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed + new Vector2(0f, -40f),
                Life = 0f,
                MaxLife = 0.7f + Nachtrit.Hash(i * 23) * 0.5f,
                Size = 5f + Nachtrit.Hash(i * 9) * 4f,
                Spin = Nachtrit.Jitter(i * 17, 8f),
                Angle = Nachtrit.Hash(i) * Mathf.Tau,
                Color = i % 3 == 0 ? Nachtrit.SealRed : Nachtrit.Ink
            });
        }
        _dirty = true;
    }

    public void Dust(Vector2 pos)
    {
        for (int i = 0; i < 7; i++)
        {
            _particles.Add(new Particle
            {
                Kind = Kind.Dust,
                Pos = pos + new Vector2(Nachtrit.Jitter(i * 7, 16f), Nachtrit.Jitter(i * 3, 3f)),
                Vel = new Vector2(Nachtrit.Jitter(i * 11, 30f), -14f - Nachtrit.Hash(i) * 26f),
                Life = 0f,
                MaxLife = 0.5f + Nachtrit.Hash(i * 5) * 0.3f,
                Size = 6f + Nachtrit.Hash(i * 13) * 8f,
                Color = Nachtrit.ParchmentDark
            });
        }
        _dirty = true;
    }

    public override void _Process(double delta)
    {
        if (!_dirty && _particles.Count == 0) return;
        float dt = (float)delta;
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Life += dt;
            if (p.Life >= p.MaxLife)
            {
                _particles.RemoveAt(i);
                continue;
            }
            p.Pos += p.Vel * dt;
            if (p.Kind == Kind.Feather)
            {
                p.Vel = new Vector2(p.Vel.X * (1f - 1.6f * dt) + Mathf.Sin(p.Life * 7f + p.Spin) * 18f * dt, p.Vel.Y + 140f * dt);
                p.Angle += p.Spin * dt;
            }
            else if (p.Kind == Kind.Spark)
            {
                p.Vel *= 1f - 2f * dt;
            }
            else
            {
                p.Vel = new Vector2(p.Vel.X * (1f - 2.2f * dt), p.Vel.Y + (p.Kind == Kind.Dust ? -30f : 220f) * dt);
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var p in _particles)
        {
            float t = p.Life / p.MaxLife;
            float alpha = 1f - t;
            switch (p.Kind)
            {
                case Kind.InkDot:
                    DrawCircle(p.Pos, p.Size * (1f - t * 0.4f), Nachtrit.WithAlpha(p.Color, alpha));
                    break;
                case Kind.Spark:
                    DrawLine(p.Pos, p.Pos - p.Vel * 0.04f, Nachtrit.WithAlpha(p.Color, alpha), 1.8f, true);
                    break;
                case Kind.Dust:
                    DrawCircle(p.Pos, p.Size * (0.6f + t * 0.8f), Nachtrit.WithAlpha(p.Color, alpha * 0.32f));
                    break;
                case Kind.Feather:
                    Vector2 dir = new Vector2(Mathf.Cos(p.Angle), Mathf.Sin(p.Angle)) * p.Size;
                    Vector2 side = new Vector2(-dir.Y, dir.X) * 0.35f;
                    DrawColoredPolygon(new[] { p.Pos - dir, p.Pos + side, p.Pos + dir, p.Pos - side * 0.4f }, Nachtrit.WithAlpha(p.Color, alpha));
                    DrawLine(p.Pos - dir * 1.3f, p.Pos + dir * 1.3f, Nachtrit.WithAlpha(Nachtrit.Bone, alpha * 0.7f), 1f, true);
                    break;
            }
        }
    }
}
