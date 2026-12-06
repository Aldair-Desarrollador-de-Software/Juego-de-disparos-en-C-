using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Disparos
{
    public class Game : Form
    {
        // ---------- Mundo virtual (se escala a cualquier tamaño de ventana) ----------
        const int VW = 1280;
        const int VH = 720;

        // ---------- Paleta minimalista ----------
        static readonly Color CLetterbox = ColorTranslator.FromHtml("#0B0C10");
        static readonly Color CBg = ColorTranslator.FromHtml("#14161C");
        static readonly Color CText = ColorTranslator.FromHtml("#E8E6E1");
        static readonly Color CDim = ColorTranslator.FromHtml("#4A4E5A");
        static readonly Color CPlayer = ColorTranslator.FromHtml("#7FD1B9");
        static readonly Color CBullet = ColorTranslator.FromHtml("#F2C14E");
        static readonly Color CChaser = ColorTranslator.FromHtml("#F0626A");
        static readonly Color CFast = ColorTranslator.FromHtml("#8D86C9");
        static readonly Color CTank = ColorTranslator.FromHtml("#F29E6B");

        enum State { Title, Playing, Paused, Over }

        class Bullet
        {
            public float X, Y, VX, VY, Life;
        }

        class Enemy
        {
            public float X, Y, VX, VY, R, Speed, Flash;
            public int HP, MaxHP, Type, Points;
            public Color Col;
        }

        class Particle
        {
            public float X, Y, VX, VY, Life, Max, Size;
            public Color Col;
        }

        // ---------- Estado ----------
        State state = State.Title;
        readonly Random rnd = new Random();
        readonly List<Bullet> bullets = new List<Bullet>();
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Particle> particles = new List<Particle>();
        readonly PointF[] stars = new PointF[70];

        float px, py, pvx, pvy;     // jugador
        float aim;                  // ángulo de apuntado
        float fireCd;               // enfriamiento del disparo
        float invuln;               // invulnerabilidad tras recibir daño
        float spawnTimer;
        float shake;
        float levelBanner;
        int lives, score, hiScore, level;

        // ---------- Entrada ----------
        readonly HashSet<Keys> down = new HashSet<Keys>();
        bool mouseDown;
        float mouseX = VW / 2f, mouseY = VH / 2f;

        // ---------- Ventana ----------
        bool full;
        FormBorderStyle prevStyle;
        FormWindowState prevState;
        Rectangle prevBounds;

        // ---------- Tiempo ----------
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double lastTime;

        // ---------- Dibujo ----------
        readonly SolidBrush brush = new SolidBrush(Color.White);
        readonly Pen pen = new Pen(Color.White, 2f);
        Font fBig, fMid, fSmall;
        readonly StringFormat center = new StringFormat();
        readonly StringFormat right = new StringFormat();

        // ---------- Sonidos ----------
        Sound sShoot, sHit, sBoom, sHurt, sOver, sLevel, sStart;

        public Game()
        {
            Text = "DISPAROS";
            ClientSize = new Size(960, 540);
            MinimumSize = new Size(480, 270);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = CLetterbox;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);

            center.Alignment = StringAlignment.Center;
            center.LineAlignment = StringAlignment.Center;
            right.Alignment = StringAlignment.Far;
            right.LineAlignment = StringAlignment.Near;

            fBig = new Font("Segoe UI Light", 84f, FontStyle.Regular, GraphicsUnit.Pixel);
            fMid = new Font("Segoe UI", 30f, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font("Segoe UI", 18f, FontStyle.Regular, GraphicsUnit.Pixel);

            for (int i = 0; i < stars.Length; i++)
                stars[i] = new PointF((float)rnd.NextDouble() * VW, (float)rnd.NextDouble() * VH);

            sShoot = new Sound(Sfx.Make(900, 260, 70, 0, 0.16), 5);
            sHit = new Sound(Sfx.Make(420, 200, 60, 2, 0.22), 4);
            sBoom = new Sound(Sfx.Make(200, 40, 260, 2, 0.40), 4);
            sHurt = new Sound(Sfx.Make(240, 60, 380, 0, 0.30), 2);
            sOver = new Sound(Sfx.Make(440, 70, 1000, 0, 0.30), 1);
            sLevel = new Sound(Sfx.Make(520, 1040, 240, 1, 0.30), 1);
            sStart = new Sound(Sfx.Make(330, 700, 200, 1, 0.30), 1);

            ResetGame();

            timer.Interval = 15;
            timer.Tick += OnTick;
            timer.Start();
            lastTime = clock.Elapsed.TotalSeconds;
        }

        // ================== Ciclo de vida ==================

        void ResetGame()
        {
            bullets.Clear();
            enemies.Clear();
            particles.Clear();
            px = VW / 2f;
            py = VH / 2f;
            pvx = pvy = 0;
            lives = 3;
            score = 0;
            level = 1;
            fireCd = 0;
            invuln = 0;
            spawnTimer = 1f;
            shake = 0;
            levelBanner = 0;
        }

        void StartGame()
        {
            ResetGame();
            state = State.Playing;
            sStart.Play();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            SetCursorHidden(false);
            Sound[] all = new Sound[] { sShoot, sHit, sBoom, sHurt, sOver, sLevel, sStart };
            foreach (Sound s in all) s.Dispose();
            base.OnFormClosed(e);
        }

        void OnTick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)(now - lastTime);
            lastTime = now;
            if (dt > 0.05f) dt = 0.05f;

            if (state == State.Playing) Update(dt);
            else if (shake > 0) shake = Math.Max(0, shake - dt * 30f);

            UpdateParticles(dt);
            Invalidate();
        }

        // ================== Lógica ==================

        void Update(float dt)
        {
            // --- Movimiento del jugador (WASD o flechas) ---
            float ax = 0, ay = 0;
            if (down.Contains(Keys.A) || down.Contains(Keys.Left)) ax -= 1;
            if (down.Contains(Keys.D) || down.Contains(Keys.Right)) ax += 1;
            if (down.Contains(Keys.W) || down.Contains(Keys.Up)) ay -= 1;
            if (down.Contains(Keys.S) || down.Contains(Keys.Down)) ay += 1;
            if (ax != 0 && ay != 0) { ax *= 0.7071f; ay *= 0.7071f; }

            const float maxSpeed = 380f;
            float accel = 2600f;
            pvx += ax * accel * dt;
            pvy += ay * accel * dt;
            float damp = (float)Math.Pow(0.0008, dt);
            if (ax == 0) pvx *= damp;
            if (ay == 0) pvy *= damp;
            float sp = (float)Math.Sqrt(pvx * pvx + pvy * pvy);
            if (sp > maxSpeed) { pvx = pvx / sp * maxSpeed; pvy = pvy / sp * maxSpeed; }

            px += pvx * dt;
            py += pvy * dt;
            px = Math.Max(16, Math.Min(VW - 16, px));
            py = Math.Max(16, Math.Min(VH - 16, py));

            aim = (float)Math.Atan2(mouseY - py, mouseX - px);

            // --- Disparo (clic o espacio, se puede mantener) ---
            fireCd -= dt;
            if ((mouseDown || down.Contains(Keys.Space)) && fireCd <= 0)
            {
                Shoot();
                fireCd = 0.11f;
            }

            if (invuln > 0) invuln -= dt;
            if (shake > 0) shake = Math.Max(0, shake - dt * 30f);
            if (levelBanner > 0) levelBanner -= dt;

            // --- Balas ---
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Bullet b = bullets[i];
                b.X += b.VX * dt;
                b.Y += b.VY * dt;
                b.Life -= dt;
                if (b.Life <= 0 || b.X < -20 || b.X > VW + 20 || b.Y < -20 || b.Y > VH + 20)
                    bullets.RemoveAt(i);
            }

            // --- Aparición de enemigos ---
            spawnTimer -= dt;
            if (spawnTimer <= 0)
            {
                SpawnEnemy();
                spawnTimer = Math.Max(0.22f, 1.15f - level * 0.08f);
            }

            // --- Enemigos ---
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy en = enemies[i];
                float dx = px - en.X, dy = py - en.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.001f) d = 0.001f;
                float tx = dx / d * en.Speed, ty = dy / d * en.Speed;
                en.VX += (tx - en.VX) * Math.Min(1f, dt * 3f);
                en.VY += (ty - en.VY) * Math.Min(1f, dt * 3f);
                en.X += en.VX * dt;
                en.Y += en.VY * dt;
                if (en.Flash > 0) en.Flash -= dt;

                // Choque con el jugador
                if (invuln <= 0 && d < en.R + 12)
                {
                    HurtPlayer();
                    Explode(en.X, en.Y, en.Col, 14, 1f);
                    enemies.RemoveAt(i);
                    if (state != State.Playing) return;
                    continue;
                }

                // Impacto de balas
                for (int j = bullets.Count - 1; j >= 0; j--)
                {
                    Bullet b = bullets[j];
                    float bx = b.X - en.X, by = b.Y - en.Y;
                    if (bx * bx + by * by < (en.R + 4) * (en.R + 4))
                    {
                        bullets.RemoveAt(j);
                        en.HP--;
                        en.Flash = 0.08f;
                        Explode(b.X, b.Y, CBullet, 3, 0.5f);
                        if (en.HP <= 0)
                        {
                            score += en.Points;
                            Explode(en.X, en.Y, en.Col, en.Type == 2 ? 30 : 16, en.Type == 2 ? 1.4f : 1f);
                            shake = Math.Max(shake, en.Type == 2 ? 7f : 3f);
                            sBoom.Play();
                            enemies.RemoveAt(i);
                            CheckLevel();
                        }
                        else
                        {
                            sHit.Play();
                        }
                        break;
                    }
                }
            }
        }

        void Shoot()
        {
            float spread = ((float)rnd.NextDouble() - 0.5f) * 0.05f;
            float a = aim + spread;
            const float speed = 980f;
            Bullet b = new Bullet();
            b.X = px + (float)Math.Cos(aim) * 20;
            b.Y = py + (float)Math.Sin(aim) * 20;
            b.VX = (float)Math.Cos(a) * speed;
            b.VY = (float)Math.Sin(a) * speed;
            b.Life = 1.2f;
            bullets.Add(b);
            // retroceso muy suave
            pvx -= (float)Math.Cos(aim) * 12f;
            pvy -= (float)Math.Sin(aim) * 12f;
            sShoot.Play();
        }

        void SpawnEnemy()
        {
            // Elegir lado de aparición fuera de la pantalla
            float x, y;
            int side = rnd.Next(4);
            if (side == 0) { x = -30; y = (float)rnd.NextDouble() * VH; }
            else if (side == 1) { x = VW + 30; y = (float)rnd.NextDouble() * VH; }
            else if (side == 2) { x = (float)rnd.NextDouble() * VW; y = -30; }
            else { x = (float)rnd.NextDouble() * VW; y = VH + 30; }

            // Tipos: más rápidos y duros al subir de nivel
            double r = rnd.NextDouble();
            double pTank = Math.Min(0.22, 0.02 + level * 0.025);
            double pFast = Math.Min(0.40, 0.10 + level * 0.04);

            Enemy en = new Enemy();
            en.X = x;
            en.Y = y;
            float boost = 1f + Math.Min(level, 12) * 0.04f;

            if (r < pTank)
            {
                en.Type = 2; en.R = 28; en.HP = en.MaxHP = 4; en.Speed = 70f * boost;
                en.Points = 50; en.Col = CTank;
            }
            else if (r < pTank + pFast)
            {
                en.Type = 1; en.R = 11; en.HP = en.MaxHP = 1; en.Speed = 230f * boost;
                en.Points = 20; en.Col = CFast;
            }
            else
            {
                en.Type = 0; en.R = 16; en.HP = en.MaxHP = 1; en.Speed = 115f * boost;
                en.Points = 10; en.Col = CChaser;
            }
            enemies.Add(en);
        }

        void HurtPlayer()
        {
            lives--;
            invuln = 1.6f;
            shake = 12f;
            Explode(px, py, CPlayer, 20, 1.2f);
            if (lives <= 0)
            {
                state = State.Over;
                if (score > hiScore) hiScore = score;
                sOver.Play();
                Explode(px, py, CText, 40, 1.6f);
            }
            else
            {
                sHurt.Play();
            }
        }

        void CheckLevel()
        {
            int newLevel = 1 + score / 300;
            if (newLevel > level)
            {
                level = newLevel;
                levelBanner = 1.6f;
                sLevel.Play();
            }
        }

        void Explode(float x, float y, Color c, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                double a = rnd.NextDouble() * Math.PI * 2;
                float s = (40f + (float)rnd.NextDouble() * 260f) * power;
                Particle p = new Particle();
                p.X = x;
                p.Y = y;
                p.VX = (float)Math.Cos(a) * s;
                p.VY = (float)Math.Sin(a) * s;
                p.Max = p.Life = 0.3f + (float)rnd.NextDouble() * 0.5f;
                p.Size = 2f + (float)rnd.NextDouble() * 3f;
                p.Col = c;
                particles.Add(p);
            }
        }

        void UpdateParticles(float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                float k = (float)Math.Pow(0.05, dt);
                p.VX *= k;
                p.VY *= k;
                p.Life -= dt;
                if (p.Life <= 0) particles.RemoveAt(i);
            }
        }

        // ================== Entrada ==================

        protected override void OnKeyDown(KeyEventArgs e)
        {
            down.Add(e.KeyCode);

            if (e.KeyCode == Keys.F11 || (e.Alt && e.KeyCode == Keys.Enter))
            {
                ToggleFullscreen();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (full) ToggleFullscreen();
                else if (state == State.Playing) state = State.Paused;
                else if (state == State.Paused) state = State.Playing;
            }
            else if (e.KeyCode == Keys.P)
            {
                if (state == State.Playing) state = State.Paused;
                else if (state == State.Paused) state = State.Playing;
            }
            else if (e.KeyCode == Keys.M)
            {
                Sound.Muted = !Sound.Muted;
            }
            else if (e.KeyCode == Keys.Enter && !e.Alt)
            {
                if (state == State.Title || state == State.Over) StartGame();
                else if (state == State.Paused) state = State.Playing;
            }

            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            down.Remove(e.KeyCode);
            base.OnKeyUp(e);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            down.Clear();
            mouseDown = false;
            if (state == State.Playing) state = State.Paused;
            base.OnDeactivate(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            UpdateMouse(e.X, e.Y);
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            UpdateMouse(e.X, e.Y);
            if (e.Button == MouseButtons.Left)
            {
                if (state == State.Title || state == State.Over) StartGame();
                else if (state == State.Paused) state = State.Playing;
                else mouseDown = true;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) mouseDown = false;
            base.OnMouseUp(e);
        }

        void UpdateMouse(int mx, int my)
        {
            float scale, offX, offY;
            GetView(out scale, out offX, out offY);
            mouseX = (mx - offX) / scale;
            mouseY = (my - offY) / scale;
        }

        void GetView(out float scale, out float offX, out float offY)
        {
            float w = Math.Max(1, ClientSize.Width);
            float h = Math.Max(1, ClientSize.Height);
            scale = Math.Min(w / VW, h / VH);
            offX = (w - VW * scale) / 2f;
            offY = (h - VH * scale) / 2f;
        }

        void ToggleFullscreen()
        {
            if (!full)
            {
                prevStyle = FormBorderStyle;
                prevState = WindowState;
                prevBounds = Bounds;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
                full = true;
            }
            else
            {
                full = false;
                FormBorderStyle = prevStyle;
                WindowState = FormWindowState.Normal;
                Bounds = prevBounds;
                WindowState = prevState;
            }
        }

        // ================== Dibujo ==================

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Todo se pinta en OnPaint para evitar parpadeo.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(CLetterbox);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            float scale, offX, offY;
            GetView(out scale, out offX, out offY);

            float sx = 0, sy = 0;
            if (shake > 0)
            {
                sx = ((float)rnd.NextDouble() - 0.5f) * shake;
                sy = ((float)rnd.NextDouble() - 0.5f) * shake;
            }

            g.TranslateTransform(offX, offY);
            g.ScaleTransform(scale, scale);
            g.SetClip(new RectangleF(0, 0, VW, VH));

            brush.Color = CBg;
            g.FillRectangle(brush, 0, 0, VW, VH);

            g.TranslateTransform(sx, sy);

            DrawStars(g);
            DrawParticles(g);
            DrawBullets(g);
            DrawEnemies(g);
            if (state != State.Title && !(state == State.Over)) DrawPlayer(g);

            g.TranslateTransform(-sx, -sy);

            DrawHud(g);
            DrawOverlay(g);
            if (state == State.Playing) DrawCrosshair(g);

            SetCursorHidden(state == State.Playing);
        }

        bool cursorHidden;

        void SetCursorHidden(bool hide)
        {
            if (hide == cursorHidden) return;
            cursorHidden = hide;
            if (hide) Cursor.Hide();
            else Cursor.Show();
        }

        void DrawStars(Graphics g)
        {
            brush.Color = Color.FromArgb(70, CDim);
            for (int i = 0; i < stars.Length; i++)
                g.FillEllipse(brush, stars[i].X, stars[i].Y, 2.5f, 2.5f);
        }

        void DrawParticles(Graphics g)
        {
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                int a = (int)(255 * Math.Max(0f, p.Life / p.Max));
                brush.Color = Color.FromArgb(a, p.Col);
                float s = p.Size * (0.4f + 0.6f * p.Life / p.Max);
                g.FillRectangle(brush, p.X - s / 2, p.Y - s / 2, s, s);
            }
        }

        void DrawBullets(Graphics g)
        {
            brush.Color = CBullet;
            pen.Color = Color.FromArgb(110, CBullet);
            pen.Width = 3f;
            for (int i = 0; i < bullets.Count; i++)
            {
                Bullet b = bullets[i];
                g.DrawLine(pen, b.X, b.Y, b.X - b.VX * 0.018f, b.Y - b.VY * 0.018f);
                g.FillEllipse(brush, b.X - 3.5f, b.Y - 3.5f, 7f, 7f);
            }
        }

        void DrawEnemies(Graphics g)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy en = enemies[i];
                Color c = en.Flash > 0 ? CText : en.Col;
                if (en.Type == 0)
                {
                    brush.Color = c;
                    g.FillEllipse(brush, en.X - en.R, en.Y - en.R, en.R * 2, en.R * 2);
                }
                else if (en.Type == 1)
                {
                    // rombo
                    brush.Color = c;
                    g.FillPolygon(brush, new PointF[] {
                        new PointF(en.X, en.Y - en.R * 1.3f),
                        new PointF(en.X + en.R * 1.3f, en.Y),
                        new PointF(en.X, en.Y + en.R * 1.3f),
                        new PointF(en.X - en.R * 1.3f, en.Y) });
                }
                else
                {
                    // cuadrado hueco con barra de vida interna
                    pen.Color = c;
                    pen.Width = 4f;
                    g.DrawRectangle(pen, en.X - en.R, en.Y - en.R, en.R * 2, en.R * 2);
                    float f = (float)en.HP / en.MaxHP;
                    brush.Color = c;
                    float inner = (en.R * 2 - 12) * f;
                    g.FillRectangle(brush, en.X - inner / 2, en.Y - inner / 2, inner, inner);
                }
            }
        }

        void DrawPlayer(Graphics g)
        {
            if (invuln > 0 && ((int)(invuln * 14) % 2 == 0)) return; // parpadeo

            float ca = (float)Math.Cos(aim), sa = (float)Math.Sin(aim);
            PointF tip = new PointF(px + ca * 20, py + sa * 20);
            PointF l = new PointF(px + (float)Math.Cos(aim + 2.55) * 16, py + (float)Math.Sin(aim + 2.55) * 16);
            PointF r = new PointF(px + (float)Math.Cos(aim - 2.55) * 16, py + (float)Math.Sin(aim - 2.55) * 16);
            PointF back = new PointF(px - ca * 6, py - sa * 6);

            brush.Color = CPlayer;
            g.FillPolygon(brush, new PointF[] { tip, l, back, r });
        }

        void DrawCrosshair(Graphics g)
        {
            pen.Color = CText;
            pen.Width = 2f;
            float x = mouseX, y = mouseY;
            g.DrawEllipse(pen, x - 9, y - 9, 18, 18);
            g.DrawLine(pen, x - 15, y, x - 5, y);
            g.DrawLine(pen, x + 5, y, x + 15, y);
            g.DrawLine(pen, x, y - 15, x, y - 5);
            g.DrawLine(pen, x, y + 5, x, y + 15);
        }

        void DrawHud(Graphics g)
        {
            if (state == State.Title) return;

            brush.Color = CText;
            g.DrawString(score.ToString("000000"), fMid, brush, 28, 18);

            brush.Color = CDim;
            g.DrawString("NIVEL " + level, fSmall, brush, 30, 60);

            RectangleF rc = new RectangleF(VW - 328, 22, 300, 30);
            g.DrawString("MEJOR " + hiScore.ToString("000000"), fSmall, brush, rc, right);

            // vidas
            for (int i = 0; i < 3; i++)
            {
                brush.Color = i < lives ? CPlayer : CDim;
                g.FillEllipse(brush, VW / 2f - 40 + i * 30, 26, 16, 16);
            }

            if (Sound.Muted)
            {
                brush.Color = CDim;
                g.DrawString("SIN SONIDO", fSmall, brush, new RectangleF(VW - 328, 52, 300, 30), right);
            }

            if (levelBanner > 0 && state == State.Playing)
            {
                int a = (int)(255 * Math.Min(1f, levelBanner));
                brush.Color = Color.FromArgb(a, CBullet);
                g.DrawString("NIVEL " + level, fMid, brush, new RectangleF(0, 120, VW, 60), center);
            }
        }

        void DrawOverlay(Graphics g)
        {
            if (state == State.Title)
            {
                Dim(g, 120);
                brush.Color = CText;
                g.DrawString("DISPAROS", fBig, brush, new RectangleF(0, 150, VW, 140), center);
                brush.Color = CPlayer;
                g.FillRectangle(brush, VW / 2f - 40, 300, 80, 3);

                brush.Color = CText;
                g.DrawString("Haz clic o pulsa ENTER para empezar", fMid, brush,
                             new RectangleF(0, 350, VW, 50), center);
                brush.Color = CDim;
                g.DrawString("WASD / flechas: moverse     Ratón: apuntar     Clic / Espacio: disparar",
                             fSmall, brush, new RectangleF(0, 440, VW, 30), center);
                g.DrawString("P / Esc: pausa     M: silencio     F11 o Alt+Enter: pantalla completa",
                             fSmall, brush, new RectangleF(0, 472, VW, 30), center);
            }
            else if (state == State.Paused)
            {
                Dim(g, 150);
                brush.Color = CText;
                g.DrawString("PAUSA", fMid, brush, new RectangleF(0, 300, VW, 60), center);
                brush.Color = CDim;
                g.DrawString("Clic o ENTER para continuar", fSmall, brush, new RectangleF(0, 350, VW, 30), center);
            }
            else if (state == State.Over)
            {
                Dim(g, 150);
                brush.Color = CChaser;
                g.DrawString("FIN DEL JUEGO", fMid, brush, new RectangleF(0, 260, VW, 60), center);
                brush.Color = CText;
                g.DrawString(score.ToString("000000"), fBig, brush, new RectangleF(0, 310, VW, 130), center);
                brush.Color = CDim;
                g.DrawString(score >= hiScore && score > 0 ? "Nuevo récord" : "Mejor: " + hiScore.ToString("000000"),
                             fSmall, brush, new RectangleF(0, 440, VW, 30), center);
                g.DrawString("Clic o ENTER para jugar de nuevo", fSmall, brush, new RectangleF(0, 475, VW, 30), center);
            }
        }

        void Dim(Graphics g, int alpha)
        {
            brush.Color = Color.FromArgb(alpha, 10, 11, 14);
            g.FillRectangle(brush, 0, 0, VW, VH);
        }
    }
}
