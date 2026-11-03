using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
	public partial class SplashForm : Form
	{
		//  CONFIGURATION
		private const int FORM_WIDTH = 900;
		private const int FORM_HEIGHT = 560;
		private const int PARTICLE_COUNT = 90;
		private const int FPS = 60;
		private const double FADEIN_STEPS = 30;
		private const double FADEOUT_STEPS = 25;

		//  COULEURS DU THÈME (calquées sur le logo AlgoTeach)
		private static readonly Color BG_DARK = Color.FromArgb(2, 13, 26);
		private static readonly Color BG_MID = Color.FromArgb(7, 24, 40);
		private static readonly Color CYAN = Color.FromArgb(6, 182, 212);
		private static readonly Color VIOLET = Color.FromArgb(139, 92, 246);
		private static readonly Color SKY = Color.FromArgb(56, 189, 248);
		private static readonly Color PURPLE = Color.FromArgb(124, 58, 237);
		private static readonly Color WHITE_SOFT = Color.FromArgb(203, 213, 225);
		private static readonly Color BORDER_COLOR = Color.FromArgb(26, 58, 92);

		//  ÉTAT INTERNE
		private Timer _renderTimer;
		private Timer _progressTimer;
		private Timer _fadeInTimer;
		private Timer _fadeOutTimer;

		private double _progressValue = 0.0;
		private double _orbitAngle = 0.0;
		private double _pulsePhase = 0.0;
		private double _underlineWidth = 0.0;
		private double _taglineOpacity = 0.0;
		private double _progressOpacity = 0.0;
		private int _msgIndex = 0;
		private string _statusText = "Initialisation...";

		private Image _logo;

		private readonly Random _rnd = new Random();
		private readonly List<ParticleData> _particles = new List<ParticleData>();

		private readonly string[] _loadingMessages = new string[]
		{
			"Initialisation du système...",
			"Chargement des modules IA...",
			"Préparation des algorithmes...",
			"Connexion aux services...",
			"Chargement de l'interface...",
			"Optimisation des ressources...",
			"Prêt !"
		};

		//  CLASSE PARTICULE
		private class ParticleData
		{
			public float X, Y, VX, VY, Size;
			public float Life;
			public float LifeSpeed;
			public Color Color;
			public bool HasGlow;
		}

		//  CONSTRUCTEUR
		public SplashForm()
		{
			FormBorderStyle = FormBorderStyle.None;
			StartPosition = FormStartPosition.CenterScreen;
			Size = new Size(FORM_WIDTH, FORM_HEIGHT);
			BackColor = Color.Black;
			TransparencyKey = Color.Black;
			Opacity = 0;
			DoubleBuffered = true;
			TopMost = true;
			ShowInTaskbar = false;

			LoadLogo();
			InitParticles();
		}

		//  CHARGEMENT DU LOGO
		private void LoadLogo()
		{
			try
			{
				string[] paths = new string[]
				{
					"logo.PNG",
					@"Resources\logo.PNG",
					System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.PNG")
				};

				foreach (string p in paths)
				{
					if (System.IO.File.Exists(p))
					{
						_logo = Image.FromFile(p);
						break;
					}
				}
			}
			catch (Exception exLogo)
			{
				System.Diagnostics.Debug.WriteLine($"[SplashForm] Chargement logo: {exLogo.Message}");
				// Logo non critique — l'application continue sans image
			}
		}

		//  INITIALISATION DES PARTICULES
		private void InitParticles()
		{
			Color[] palette = new Color[]
			{
				CYAN, VIOLET, SKY, PURPLE,
				Color.FromArgb(255, 255, 255)
			};

			for (int i = 0; i < PARTICLE_COUNT; i++)
			{
				float size = (float)(_rnd.NextDouble() * 3.5 + 0.8);
				_particles.Add(new ParticleData
				{
					X = (float)(_rnd.NextDouble() * FORM_WIDTH),
					Y = (float)(_rnd.NextDouble() * FORM_HEIGHT),
					VX = (float)((_rnd.NextDouble() - 0.5) * 0.5),
					VY = (float)(-_rnd.NextDouble() * 0.7 - 0.15),
					Size = size,
					Life = (float)_rnd.NextDouble(),
					LifeSpeed = (float)(_rnd.NextDouble() * 0.004 + 0.002),
					Color = palette[_rnd.Next(palette.Length)],
					HasGlow = size > 2.5f
				});
			}
		}

		//  DÉMARRAGE
		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			StartFadeIn();
		}

		//  FADE IN
		private void StartFadeIn()
		{
			_renderTimer = new Timer();
			_renderTimer.Interval = 1000 / FPS;
			_renderTimer.Tick += OnRenderTick;
			_renderTimer.Start();

			int step = 0;
			_fadeInTimer = new Timer();
			_fadeInTimer.Interval = 16;
			_fadeInTimer.Tick += delegate
			{
				step++;
				double t = step / FADEIN_STEPS;
				Opacity = Math.Min(1.0, EaseOut(t));

				if (step >= 15) _underlineWidth = Math.Min(380, _underlineWidth + 18);
				if (step >= 22) _taglineOpacity = Math.Min(1.0, _taglineOpacity + 0.08);
				if (step >= 28) _progressOpacity = Math.Min(1.0, _progressOpacity + 0.10);

				if (step >= (int)FADEIN_STEPS)
				{
					Opacity = 1.0;
					_fadeInTimer.Stop();
					StartLoading();
				}
			};
			_fadeInTimer.Start();
		}

		private void OnRenderTick(object sender, EventArgs e)
		{
			UpdateParticles();
			_orbitAngle = (_orbitAngle + 1.2) % 360;
			_pulsePhase += 0.04;
			Invalidate();
		}

		//  CHARGEMENT SIMULÉ
		private void StartLoading()
		{
			_progressTimer = new Timer();
			_progressTimer.Interval = 35;
			_progressTimer.Tick += delegate
			{
				double inc = _progressValue < 30 ? 1.3 :
							 _progressValue < 60 ? 0.8 :
							 _progressValue < 85 ? 1.1 :
							 _progressValue < 95 ? 0.4 : 1.8;

				_progressValue = Math.Min(100, _progressValue + inc);

				int newIdx = (int)(_progressValue / 100.0 * (_loadingMessages.Length - 1));
				if (newIdx != _msgIndex && newIdx < _loadingMessages.Length)
				{
					_msgIndex = newIdx;
					_statusText = _loadingMessages[_msgIndex];
				}

				if (_progressValue >= 100)
				{
					_progressTimer.Stop();
					_statusText = _loadingMessages[_loadingMessages.Length - 1];

					Task.Delay(700).ContinueWith(delegate
					{
						Invoke(new Action(StartFadeOut));
					});
				}
			};
			_progressTimer.Start();
		}

		// ──────────────────────────────────────────────
		//  FADE OUT
		// ──────────────────────────────────────────────
		private void StartFadeOut()
		{
			int step = 0;
			_fadeOutTimer = new Timer();
			_fadeOutTimer.Interval = 16;
			_fadeOutTimer.Tick += delegate
			{
				step++;
				double t = step / FADEOUT_STEPS;
				Opacity = Math.Max(0.0, 1.0 - EaseIn(t));

				if (step >= (int)FADEOUT_STEPS)
				{
					_fadeOutTimer.Stop();
					if (_renderTimer != null) _renderTimer.Stop();
					LaunchMainWindow();
				}
			};
			_fadeOutTimer.Start();
		}

		// ──────────────────────────────────────────────
		//  LANCEMENT FENÊTRE PRINCIPALE
		// ──────────────────────────────────────────────
		private void LaunchMainWindow()
		{
			DialogResult = DialogResult.OK;
			Close();
		}

		// ══════════════════════════════════════════════════════════
		//  MISE À JOUR DES PARTICULES
		// ══════════════════════════════════════════════════════════
		private void UpdateParticles()
		{
			foreach (ParticleData p in _particles)
			{
				p.Life += p.LifeSpeed;
				if (p.Life > 1f) p.Life = 0f;

				p.X += p.VX + (float)(Math.Sin(p.Life * Math.PI * 2.5) * 0.18);
				p.Y += p.VY;

				if (p.Y < -10 || p.X < -10 || p.X > FORM_WIDTH + 10)
				{
					p.X = (float)(_rnd.NextDouble() * FORM_WIDTH);
					p.Y = FORM_HEIGHT + 5;
					p.Life = 0f;
				}
			}
		}

		// ══════════════════════════════════════════════════════════
		//  PEINTURE PRINCIPALE
		// ══════════════════════════════════════════════════════════
		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.CompositingQuality = CompositingQuality.HighQuality;

			Rectangle bounds = new Rectangle(0, 0, FORM_WIDTH, FORM_HEIGHT);

			DrawBackground(g, bounds);
			DrawParticles(g);
			DrawHaloGlow(g, bounds);
			DrawLogo(g, bounds);
			DrawOrbit(g, bounds);
			DrawTitle(g, bounds);
			DrawTagline(g, bounds);
			DrawProgressSection(g, bounds);
			DrawVersion(g, bounds);
			DrawBorder(g, bounds);
		}

		// ──────────────────────────────────────────────
		//  1. FOND
		// ──────────────────────────────────────────────
		private void DrawBackground(Graphics g, Rectangle b)
		{
			using (GraphicsPath path = RoundRect(b, 18))
			{
				using (LinearGradientBrush bgBrush = new LinearGradientBrush(
					b, BG_DARK, BG_MID, LinearGradientMode.ForwardDiagonal))
				{
					g.FillPath(bgBrush, path);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  2. PARTICULES
		// ──────────────────────────────────────────────
		private void DrawParticles(Graphics g)
		{
			foreach (ParticleData p in _particles)
			{
				float t = p.Life;
				float opacity = t < 0.2f ? t / 0.2f :
								t < 0.8f ? 1f :
								(1f - t) / 0.2f;

				int alpha = (int)(opacity * (p.HasGlow ? 200 : 130));
				alpha = Math.Max(0, Math.Min(255, alpha));

				if (p.HasGlow)
				{
					int glowAlpha = Math.Max(0, Math.Min(255, (int)(opacity * 40)));
					float gs = p.Size * 3.5f;
					using (GraphicsPath glowPath = new GraphicsPath())
					{
						glowPath.AddEllipse(p.X - gs / 2, p.Y - gs / 2, gs, gs);
						using (PathGradientBrush glowBrush = new PathGradientBrush(glowPath))
						{
							glowBrush.CenterColor = Color.FromArgb(glowAlpha, p.Color);
							glowBrush.SurroundColors = new Color[] { Color.Transparent };
							glowBrush.CenterPoint = new PointF(p.X, p.Y);
							g.FillPath(glowBrush, glowPath);
						}
					}
				}

				using (SolidBrush brush = new SolidBrush(Color.FromArgb(alpha, p.Color)))
				{
					g.FillEllipse(brush, p.X - p.Size / 2, p.Y - p.Size / 2, p.Size, p.Size);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  3. HALO DE FOND
		// ──────────────────────────────────────────────
		private void DrawHaloGlow(Graphics g, Rectangle b)
		{
			DrawRadialGlow(g, b.Width / 2f, b.Height * 0.38f, 320, 180,
				Color.FromArgb(30, VIOLET), Color.Transparent);

			DrawRadialGlow(g, b.Width / 2f, b.Height * 0.92f, 280, 100,
				Color.FromArgb(20, CYAN), Color.Transparent);
		}

		private void DrawRadialGlow(Graphics g, float cx, float cy,
									float rx, float ry, Color inner, Color outer)
		{
			using (GraphicsPath path = new GraphicsPath())
			{
				path.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
				using (PathGradientBrush brush = new PathGradientBrush(path))
				{
					brush.CenterColor = inner;
					brush.SurroundColors = new Color[] { outer };
					brush.CenterPoint = new PointF(cx, cy);
					g.FillPath(brush, path);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  4. LOGO
		// ──────────────────────────────────────────────
		private void DrawLogo(Graphics g, Rectangle b)
		{
			int logoSize = 170;
			float cx = b.Width / 2f;
			float cy = b.Height * 0.33f;
			float pulse = (float)(1.0 + Math.Sin(_pulsePhase) * 0.03);

			float haloR = logoSize * 0.65f * pulse;
			using (GraphicsPath haloPath = new GraphicsPath())
			{
				haloPath.AddEllipse(cx - haloR, cy - haloR, haloR * 2, haloR * 2);
				using (PathGradientBrush haloBrush = new PathGradientBrush(haloPath))
				{
					haloBrush.CenterColor = Color.FromArgb(60, CYAN);
					haloBrush.SurroundColors = new Color[] { Color.Transparent };
					haloBrush.CenterPoint = new PointF(cx, cy);
					g.FillPath(haloBrush, haloPath);
				}
			}

			if (_logo != null)
			{
				float s = logoSize * pulse;
				RectangleF logoRect = new RectangleF(cx - s / 2, cy - s / 2, s, s);

				// Ombre portée
				ColorMatrix shadowMatrix = new ColorMatrix();
				shadowMatrix.Matrix33 = 0.35f;
				using (ImageAttributes shadowAttr = new ImageAttributes())
				{
					shadowAttr.SetColorMatrix(shadowMatrix);
					g.DrawImage(_logo,
						   new Rectangle((int)(cx - s / 2 + 4), (int)(cy - s / 2 + 4), (int)s, (int)s),
						   0, 0, _logo.Width, _logo.Height,
						   GraphicsUnit.Pixel, shadowAttr);
				}

				g.DrawImage(_logo, logoRect);
			}
			else
			{
				DrawPlaceholderLogo(g, cx, cy, logoSize * pulse);
			}
		}

		private void DrawPlaceholderLogo(Graphics g, float cx, float cy, float size)
		{
			using (Pen pen = new Pen(CYAN, 2))
			{
				g.DrawEllipse(pen, cx - size / 2, cy - size / 2, size, size);
			}
			using (Font font = new Font("Segoe UI", 20, FontStyle.Bold))
			{
				using (SolidBrush brush = new SolidBrush(CYAN))
				{
					g.DrawString("AT", font, brush, cx - 20, cy - 14);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  5. ANNEAU ORBITAL
		// ──────────────────────────────────────────────
		private void DrawOrbit(Graphics g, Rectangle b)
		{
			float cx = b.Width / 2f;
			float cy = b.Height * 0.33f;
			float r = 105f;

			using (Pen pen = new Pen(Color.FromArgb(80, CYAN), 1.5f))
			{
				pen.DashPattern = new float[] { 4, 8 };
				g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
			}

			float r2 = 90f;
			using (Pen pen2 = new Pen(Color.FromArgb(40, VIOLET), 1f))
			{
				pen2.DashPattern = new float[] { 2, 12 };
				g.DrawEllipse(pen2, cx - r2, cy - r2, r2 * 2, r2 * 2);
			}

			// Point orbital principal
			double rad = _orbitAngle * Math.PI / 180.0;
			float dotX = cx + (float)(r * Math.Cos(rad));
			float dotY = cy + (float)(r * Math.Sin(rad));

			// Traînée
			for (int i = 1; i <= 8; i++)
			{
				double trailRad = (_orbitAngle - i * 5) * Math.PI / 180.0;
				float tx = cx + (float)(r * Math.Cos(trailRad));
				float ty = cy + (float)(r * Math.Sin(trailRad));
				int alpha = (int)(80 * (1.0 - i / 8.0));
				float ts = 4f * (1f - i / 8f);
				using (SolidBrush trailBrush = new SolidBrush(Color.FromArgb(alpha, SKY)))
				{
					g.FillEllipse(trailBrush, tx - ts / 2, ty - ts / 2, ts, ts);
				}
			}

			DrawGlowDot(g, dotX, dotY, 5f, SKY);

			// Second point à 180°
			float dotX2 = cx + (float)(r * Math.Cos(rad + Math.PI));
			float dotY2 = cy + (float)(r * Math.Sin(rad + Math.PI));
			DrawGlowDot(g, dotX2, dotY2, 3.5f, VIOLET);
		}

		private void DrawGlowDot(Graphics g, float x, float y, float size, Color color)
		{
			float gs = size * 4;
			using (GraphicsPath glowPath = new GraphicsPath())
			{
				glowPath.AddEllipse(x - gs, y - gs, gs * 2, gs * 2);
				using (PathGradientBrush glowBrush = new PathGradientBrush(glowPath))
				{
					glowBrush.CenterColor = Color.FromArgb(120, color);
					glowBrush.SurroundColors = new Color[] { Color.Transparent };
					glowBrush.CenterPoint = new PointF(x, y);
					g.FillPath(glowBrush, glowPath);
				}
			}
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillEllipse(brush, x - size / 2, y - size / 2, size, size);
			}
		}

		// ──────────────────────────────────────────────
		//  6. TITRE "AlgoTeach"
		// ──────────────────────────────────────────────
		private void DrawTitle(Graphics g, Rectangle b)
		{
			float cx = b.Width / 2f;
			float cy = b.Height * 0.595f;

			using (Font fontAlgo = new Font("Segoe UI", 46, FontStyle.Bold))
			{
				using (Font fontTeach = new Font("Segoe UI", 46, FontStyle.Bold))
				{
					SizeF sAlgo = g.MeasureString("Algo", fontAlgo);
					SizeF sTeach = g.MeasureString("Teach", fontTeach);

					float totalW = sAlgo.Width + sTeach.Width - 12;
					float startX = cx - totalW / 2f;
					float titleY = cy - sAlgo.Height / 2f;

					// Halo derrière
					using (Font fontHalo = new Font("Segoe UI", 52, FontStyle.Bold))
					{
						using (SolidBrush haloBrush = new SolidBrush(Color.FromArgb(15, CYAN)))
						{
							g.DrawString("AlgoTeach", fontHalo, haloBrush, startX - 6, titleY - 4);
						}
					}

					// "Algo" — gradient blanc
					RectangleF algoRect = new RectangleF(startX, titleY, sAlgo.Width, sAlgo.Height);
					DrawGradientText(g, "Algo", fontAlgo, algoRect,
						Color.FromArgb(255, 255, 255),
						Color.FromArgb(180, 203, 213, 225));

					// "Teach" — gradient cyan→violet
					RectangleF teachRect = new RectangleF(startX + sAlgo.Width - 6, titleY, sTeach.Width, sTeach.Height);
					DrawGradientText(g, "Teach", fontTeach, teachRect, CYAN, PURPLE);

					// Soulignement animé
					DrawUnderline(g, cx, cy + sAlgo.Height / 2f + 6);
				}
			}
		}

		private void DrawGradientText(Graphics g, string text, Font font,
									  RectangleF rect, Color c1, Color c2)
		{
			using (LinearGradientBrush brush = new LinearGradientBrush(
				new PointF(rect.Left, rect.Top),
				new PointF(rect.Right, rect.Bottom),
				c1, c2))
			{
				g.DrawString(text, font, brush, rect.X, rect.Y);
			}
		}

		private void DrawUnderline(Graphics g, float cx, float y)
		{
			if (_underlineWidth <= 0) return;

			float w = (float)_underlineWidth;
			float x = cx - w / 2f;

			// Fond semi-transparent
			ColorBlend bgBlend = new ColorBlend(3);
			bgBlend.Colors = new Color[] { Color.Transparent, Color.FromArgb(30, CYAN), Color.Transparent };
			bgBlend.Positions = new float[] { 0f, 0.5f, 1f };

			using (LinearGradientBrush bgBrush = new LinearGradientBrush(
				new PointF(x, y), new PointF(x + w, y + 1), Color.Transparent, Color.Transparent))
			{
				bgBrush.InterpolationColors = bgBlend;
				g.FillRectangle(bgBrush, x, y, w, 2);
			}

			// Ligne lumineuse pulsante
			float gp = (float)(0.7 + Math.Sin(_pulsePhase * 1.3) * 0.3);

			ColorBlend glowBlend = new ColorBlend(5);
			glowBlend.Colors = new Color[]
			{
				Color.Transparent,
				Color.FromArgb((int)(180 * gp), VIOLET),
				Color.FromArgb((int)(255 * gp), CYAN),
				Color.FromArgb((int)(180 * gp), VIOLET),
				Color.Transparent
			};
			glowBlend.Positions = new float[] { 0f, 0.2f, 0.5f, 0.8f, 1f };

			using (LinearGradientBrush glowBrush = new LinearGradientBrush(
				new PointF(x, y), new PointF(x + w, y + 1), Color.Transparent, Color.Transparent))
			{
				glowBrush.InterpolationColors = glowBlend;
				g.FillRectangle(glowBrush, x, y, w, 2);
			}
		}

		// ──────────────────────────────────────────────
		//  7. TAGLINE
		// ──────────────────────────────────────────────
		private void DrawTagline(Graphics g, Rectangle b)
		{
			if (_taglineOpacity <= 0) return;

			string tagline = "Intelligence  •  Apprentissage  •  Innovation";
			using (Font font = new Font("Segoe UI Light", 11, FontStyle.Regular))
			{
				SizeF sz = g.MeasureString(tagline, font);
				float x = b.Width / 2f - sz.Width / 2f;
				float y = b.Height * 0.695f;

				int alpha = (int)(_taglineOpacity * 130);
				using (SolidBrush brush = new SolidBrush(Color.FromArgb(alpha, 148, 163, 184)))
				{
					g.DrawString(tagline, font, brush, x, y);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  8. BARRE DE CHARGEMENT + STATUS
		// ──────────────────────────────────────────────
		private void DrawProgressSection(Graphics g, Rectangle b)
		{
			if (_progressOpacity <= 0) return;

			int alpha255 = (int)(_progressOpacity * 255);
			float margin = 80f;
			float barY = b.Height * 0.80f;
			float barW = b.Width - margin * 2;
			float barH = 10f;
			float barX = margin;

			// Texte statut
			using (Font fontStatus = new Font("Segoe UI", 10.5f))
			{
				int aStatus = (int)(_progressOpacity * 160);
				using (SolidBrush brushStatus = new SolidBrush(Color.FromArgb(aStatus, 74, 122, 155)))
				{
					g.DrawString(_statusText, fontStatus, brushStatus, barX, barY - 24);
				}

				string pct = ((int)_progressValue) + "%";
				SizeF pctSz = g.MeasureString(pct, fontStatus);
				using (SolidBrush brushPct = new SolidBrush(Color.FromArgb(alpha255, CYAN)))
				{
					g.DrawString(pct, fontStatus, brushPct, barX + barW - pctSz.Width, barY - 24);
				}
			}

			// Fond de la barre
			using (GraphicsPath trackPath = RoundRect(
				new Rectangle((int)barX, (int)barY, (int)barW, (int)barH), 5))
			{
				using (SolidBrush trackBrush = new SolidBrush(
					Color.FromArgb((int)(_progressOpacity * 100), 26, 42, 74)))
				{
					g.FillPath(trackBrush, trackPath);
				}
			}

			// Remplissage
			float fillW = (float)(_progressValue / 100.0 * barW);
			if (fillW > 6)
			{
				using (GraphicsPath fillPath = RoundRect(
					new Rectangle((int)barX, (int)barY, (int)fillW, (int)barH), 5))
				{
					using (LinearGradientBrush fillBrush = new LinearGradientBrush(
						new PointF(barX, barY),
						new PointF(barX + barW, barY),
						VIOLET, SKY))
					{
						g.FillPath(fillBrush, fillPath);
					}
				}

				// Reflet brillant
				float shineH = barH * 0.45f;
				using (GraphicsPath shinePath = RoundRect(
					new Rectangle((int)barX, (int)barY, (int)fillW, (int)shineH), 5))
				{
					using (LinearGradientBrush shineBrush = new LinearGradientBrush(
						new PointF(barX, barY),
						new PointF(barX, barY + shineH),
						Color.FromArgb((int)(_progressOpacity * 90), Color.White),
						Color.Transparent))
					{
						g.FillPath(shineBrush, shinePath);
					}
				}

				// Glow au bout de la barre
				float glowAlpha = (float)(_progressOpacity * 0.6 *
					(0.6 + Math.Sin(_pulsePhase * 2) * 0.4));
				DrawRadialGlow(g, barX + fillW, barY + barH / 2,
					30, 14,
					Color.FromArgb((int)(glowAlpha * 120), CYAN),
					Color.Transparent);
			}

			// Bordure de la barre
			using (GraphicsPath trackBorderPath = RoundRect(
				new Rectangle((int)barX, (int)barY, (int)barW, (int)barH), 5))
			{
				using (Pen borderPen = new Pen(Color.FromArgb(
					(int)(_progressOpacity * 50), BORDER_COLOR), 1))
				{
					g.DrawPath(borderPen, trackBorderPath);
				}
			}

			// Marqueurs 25 / 50 / 75%
			float[] marks = new float[] { 0.25f, 0.5f, 0.75f };
			foreach (float pctMark in marks)
			{
				float mx = barX + barW * pctMark;
				using (Pen markPen = new Pen(Color.FromArgb(
					(int)(_progressOpacity * 40), WHITE_SOFT), 1))
				{
					g.DrawLine(markPen, mx, barY, mx, barY + barH);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  9. VERSION
		// ──────────────────────────────────────────────
		private void DrawVersion(Graphics g, Rectangle b)
		{
			string ver = "v3.0.0  —  © 2026 AlgoTeach";
			using (Font font = new Font("Segoe UI", 9.5f, FontStyle.Regular))
			{
				SizeF sz = g.MeasureString(ver, font);
				float x = b.Width / 2f - sz.Width / 2f;
				float y = b.Height - 26;

				using (SolidBrush brush = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
				{
					g.DrawString(ver, font, brush, x, y);
				}
			}
		}

		// ──────────────────────────────────────────────
		//  10. BORDURE ARRONDIE
		// ──────────────────────────────────────────────
		private void DrawBorder(Graphics g, Rectangle b)
		{
			using (GraphicsPath path = RoundRect(b, 18))
			{
				using (Pen pen = new Pen(Color.FromArgb(60, BORDER_COLOR), 1.5f))
				{
					g.DrawPath(pen, path);
				}
			}

			// Coin haut-gauche cyan
			using (Pen accentPen = new Pen(Color.FromArgb(100, CYAN), 1.5f))
			{
				g.DrawArc(accentPen, 2, 2, 36, 36, 180, 90);
			}

			// Coin bas-droit violet
			using (Pen accentPen2 = new Pen(Color.FromArgb(80, VIOLET), 1.5f))
			{
				g.DrawArc(accentPen2, b.Width - 38, b.Height - 38, 36, 36, 0, 90);
			}
		}

		// ══════════════════════════════════════════════════════════
		//  UTILITAIRES
		// ══════════════════════════════════════════════════════════
		private static GraphicsPath RoundRect(Rectangle r, int radius)
		{
			int d = radius * 2;
			GraphicsPath path = new GraphicsPath();
			path.AddArc(r.X, r.Y, d, d, 180, 90);
			path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
			path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
			path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
			path.CloseFigure();
			return path;
		}

		private static double EaseOut(double t) { return 1 - Math.Pow(1 - t, 3); }
		private static double EaseIn(double t) { return t * t * t; }

		// ══════════════════════════════════════════════════════════
		//  RÉGION ARRONDIE DE LA FENÊTRE
		// ══════════════════════════════════════════════════════════
		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			if (Width > 0 && Height > 0)
			{
				GraphicsPath path = RoundRect(new Rectangle(0, 0, Width, Height), 18);
				Region = new Region(path);
			}
		}
	}
}
