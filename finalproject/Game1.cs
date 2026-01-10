using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace finalproject;

public class Game1 : Game
{
    enum GameState { Playing, LevelUp, GameOver }
    GameState currentState = GameState.Playing;

    SpriteFont gameFont;

    Matrix cameraTransform;
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    Texture2D playerTexture;
    Texture2D swordTexture;
    Vector2 playerPosition;

    float rotationAngle = 0f; // Kılıcın dönme açısı
    float orbitRadius = 100f; // Kılıcın karaktere uzaklığı
    float rotationSpeed = 3f; // Dönüş hızı

    Vector2 velocity = Vector2.Zero;
    float acceleration = 2000f;
    float friction = 10f;

    List<Enemy> enemies = new List<Enemy>();

    List<ExperienceGem> gems = new List<ExperienceGem>();
    Texture2D gemTexture; // MGCB Editor'den bir elmas görseli eklemeyi unutma
    int playerXP = 0;
    int xpToNextLevel = 100; // İlk seviye için gereken XP
    int playerHealth = 10; // Karakterin sağlığı
    int killCount = 0; // Öldürdüğümüz zombi sayısı
    float playTime = 0f; // Oynanan süre
    int currentLevel = 0; // Şuan ki level
    Texture2D enemyTexture;
    float spawnTimer = 0f; // Düşman çıkma süresini tutar
    float spawnInterval = 1.5f; // Düşman çıkma aralığı (level arttıkça azalır)
    float baseEnemySpeed = 150f; // Düşman hızı (level arttıkça artar)

    SpriteEffects playerSide = SpriteEffects.None;

    int swordCount = 1; // Başlangıçta 1 kılıç
    List<Vector2> swordPositions = new List<Vector2>();
    KeyboardState previousKeyState = Keyboard.GetState();

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        // TODO: Add your initialization logic here

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        playerTexture = Content.Load<Texture2D>("character");
        swordTexture = Content.Load<Texture2D>("sword");
        enemyTexture = Content.Load<Texture2D>("enemyzombie");
        gemTexture = Content.Load<Texture2D>("gem");
        gameFont = Content.Load<SpriteFont>("myfont");

        playerPosition = new Vector2(400, 240);

        // TODO: use this.Content to load your game content here
    }

    protected override void Update(GameTime gameTime)
    {

        if (currentState == GameState.Playing)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            playTime += dt; // Zamanı takip et
            KeyboardState kState = Keyboard.GetState();
            Vector2 input = Vector2.Zero;

            if (kState.IsKeyDown(Keys.W)) input.Y -= 1;
            if (kState.IsKeyDown(Keys.S)) input.Y += 1;
            if (kState.IsKeyDown(Keys.A)) { input.X -= 1; playerSide = SpriteEffects.FlipHorizontally; }
            if (kState.IsKeyDown(Keys.D)) { input.X += 1; playerSide = SpriteEffects.None; }

            if (input != Vector2.Zero) input.Normalize();

            velocity += input * acceleration * dt;
            playerPosition += velocity * dt;
            velocity -= velocity * friction * dt;

            rotationAngle += rotationSpeed * dt;

            swordPositions.Clear();
            for (int i = 0; i < swordCount; i++)
            {
                float offset = (MathF.PI * 2 / swordCount) * i;
                float pulse = MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 3) * 12f;
                float dynamicRadius = orbitRadius + pulse;

                float x = playerPosition.X + MathF.Cos(rotationAngle + offset) * dynamicRadius;
                float y = playerPosition.Y + MathF.Sin(rotationAngle + offset) * dynamicRadius;
                swordPositions.Add(new Vector2(x, y));
            }

            spawnTimer += dt;
            if (spawnTimer > spawnInterval)
            {
                Random rnd = new Random();
                Vector2 spawnPos = Vector2.Zero;
                int side = rnd.Next(0, 4); // 0: Üst, 1: Alt, 2: Sol, 3: Sağ

                switch (side)
                {
                    case 0: // Üst
                        spawnPos = new Vector2(rnd.Next(-50, 850), -50);
                        break;
                    case 1: // Alt
                        spawnPos = new Vector2(rnd.Next(-50, 850), 530);
                        break;
                    case 2: // Sol
                        spawnPos = new Vector2(-50, rnd.Next(-50, 530));
                        break;
                    case 3: // Sağ
                        spawnPos = new Vector2(850, rnd.Next(-50, 530));
                        break;
                }

                enemies.Add(new Enemy(spawnPos, baseEnemySpeed));
                spawnTimer = 0;
            }

            // 2. Düşmanları Hareket Ettir
            foreach (var enemy in enemies)
            {
                enemy.Update(playerPosition, dt);
            }

            // Zombilerin oyuncuya çarptığı kontrolü
            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                if (Vector2.Distance(playerPosition, enemies[e].Position) < 25f) // Oyuncu radyusı ~20-25
                {
                    playerHealth--; // 1 can kaybetsin
                    enemies.RemoveAt(e); // Zombi ölsün

                    if (playerHealth <= 0)
                    {
                        currentState = GameState.GameOver;
                    }
                    break;
                }
            }

            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                bool enemyHit = false;
                Vector2 enemyCenter = enemies[e].Position;

                foreach (var swordPos in swordPositions)
                {
                    // m = -0.2f yaparak kabzanın biraz gerisinden başlatıyoruz (Dibine girenler için)
                    // m += 0.1f yaparak hattı çok daha sıkı tarıyoruz
                    for (float m = -0.2f; m <= 1.2f; m += 0.1f)
                    {
                        Vector2 checkPoint = swordPos + new Vector2(
                            MathF.Cos(rotationAngle) * (m * 80f), // 80f kılıç boyu
                            MathF.Sin(rotationAngle) * (m * 80f)
                        );

                        if (Vector2.Distance(checkPoint, enemyCenter) < enemies[e].Radius + 5f)
                        {
                            enemyHit = true;
                            break;
                        }
                    }
                    if (enemyHit) break;
                }





                if (enemyHit)
                {
                    // Düşmanın öldüğü tam noktaya bir elmas ekle
                    Vector2 deathPos = enemies[e].Position;
                    gems.Add(new ExperienceGem(deathPos));
                    killCount++; // Kill sayısını artır
                    enemies.RemoveAt(e);
                    continue; // Sonraki düşmana geç
                }


            }

            for (int g = gems.Count - 1; g >= 0; g--)
            {
                // Oyuncu ile elmas arasındaki mesafe 40 pikselden azsa topla
                if (Vector2.Distance(playerPosition, gems[g].Position) < 80f)
                {
                    playerXP += gems[g].Value;
                    gems.RemoveAt(g);

                    // SEVİYE ATLAMA KONTROLÜ
                    if (playerXP >= xpToNextLevel)
                    {
                        currentLevel++; // Level artır
                        currentState = GameState.LevelUp; // Level Up menüsüne geç
                    }
                }
            }


        }

        else if (currentState == GameState.LevelUp)
        {
            // Burada sadece seçim yapılmasını bekleyeceğiz
            KeyboardState kState = Keyboard.GetState();

            // Tuş basılı olup da önceki frame'de basılı değil mi? (Tuş bırakıldığında tetikleme)
            if (kState.IsKeyUp(Keys.D1) && previousKeyState.IsKeyDown(Keys.D1))
            {
                swordCount++;
                ResetLevelUp();
            }
            else if (kState.IsKeyUp(Keys.D2) && previousKeyState.IsKeyDown(Keys.D2))
            {
                rotationSpeed += 2f;
                ResetLevelUp();
            }

            previousKeyState = kState;
        }

        else if (currentState == GameState.GameOver)
        {
            // Oyun Bitti ekranı
            KeyboardState kState = Keyboard.GetState();
            if (kState.IsKeyDown(Keys.R))
            {
                // Oyunu yeniden başlat
                ResetGame();
            }
        }

        if (currentState == GameState.Playing || currentState == GameState.LevelUp)
        {
            previousKeyState = Keyboard.GetState();
        }

        void ResetGame()
        {
            // Oyunu başlat
            playerHealth = 10;
            killCount = 0;
            playTime = 0f;
            currentLevel = 0;
            playerXP = 0;
            xpToNextLevel = 100;
            spawnInterval = 1.5f;
            baseEnemySpeed = 150f;
            rotationSpeed = 3f; // Reset rotation speed
            enemies.Clear();
            gems.Clear();
            swordCount = 1;

            currentState = GameState.Playing;
        }

        void ResetLevelUp()
        {
            playerXP = 0;
            xpToNextLevel += 50;

            // Zombi sayısı ve hızı artsın
            spawnInterval *= 0.85f; // Spawn aralığını %15 azalt (daha sık çıksın)
            baseEnemySpeed *= 1.15f; // Zombi hızını %15 artır

            currentState = GameState.Playing;
        }

        // Karakteri ekranın ortasına (400, 240) sabitlemek için dünyayı kaydırıyoruz
        cameraTransform = Matrix.CreateTranslation(-playerPosition.X + 400, -playerPosition.Y + 240, 0);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (currentState == GameState.GameOver)
        {
            GraphicsDevice.Clear(Color.DarkRed);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            string stats = $"GAME OVER!\n\nKill: {killCount}\nLevel: {currentLevel}\nTime: {(int)playTime}s\n\nPress R to Restart";
            _spriteBatch.DrawString(gameFont, stats, new Vector2(150, 150), Color.White);
            _spriteBatch.End();
            base.Draw(gameTime);
            return;
        }

        GraphicsDevice.Clear(Color.CornflowerBlue);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, transformMatrix: cameraTransform);

        Vector2 playerOrigin = new Vector2(playerTexture.Width / 2, playerTexture.Height / 2);
        _spriteBatch.Draw(playerTexture, playerPosition, null, Color.White, 0f, playerOrigin, 0.5f, playerSide, 0f);

        Vector2 swordOrigin = new Vector2(swordTexture.Width / 2, swordTexture.Height / 2);

        int i = 0;
        foreach (Vector2 pos in swordPositions)
        {
            float offset = (MathF.PI * 2 / swordCount) * i;
            // Draw içinde kılıç çizimi:
            _spriteBatch.Draw(swordTexture, swordPositions[i], null, Color.White, rotationAngle + offset + 1.57f, swordOrigin, 0.3f, SpriteEffects.None, 0f);
            i++;
        }

        foreach (var enemy in enemies)
        {
            Vector2 enemyOrigin = new Vector2(enemyTexture.Width / 2, enemyTexture.Height / 2);

            // Sondan bir önceki parametreye enemy.Side yazdık
            _spriteBatch.Draw(enemyTexture, enemy.Position, null, Color.White,
                              0f, enemyOrigin, 0.4f, enemy.Side, 0f);
        }

        // Draw metodu içinde:
        foreach (var gem in gems)
        {
            Vector2 gemOrigin = new Vector2(gemTexture.Width / 2, gemTexture.Height / 2);

            // Buradaki 0.1f değerini elmas istediğin boyuta gelene kadar düşür (0.05f vb.)
            _spriteBatch.Draw(gemTexture, gem.Position, null, Color.White, 0f, gemOrigin, 0.1f, SpriteEffects.None, 0f);
        }

        _spriteBatch.End();

        _spriteBatch.Begin();
        // UI Göster
        if (currentState == GameState.Playing)
        {
            _spriteBatch.DrawString(gameFont, "HP: " + playerHealth, new Vector2(10, 10), Color.Red);
            _spriteBatch.DrawString(gameFont, "Level: " + currentLevel, new Vector2(10, 40), Color.White);
        }

        if (currentState == GameState.LevelUp)
        {
            GraphicsDevice.Clear(Color.DarkSlateBlue);
            _spriteBatch.DrawString(gameFont, "LEVEL UP!\n1 - Sword Count\n2 - Rotation Speed", new Vector2(200, 200), Color.Yellow);
        }


        _spriteBatch.End();

        // Debug: Kılıcın vuruş noktalarını beyaz kare yap (1x1 beyaz pixel texture'ın varsa)
        // Yoksa sadece kodu oku, mantığı anla:
        // Kılıcın ucuna küçük bir nokta çizdirerek "Acaba kılıç ucu nerede?" sorusunu çözebilirsin.
        base.Draw(gameTime);
    }

    public class Enemy
    {
        public Vector2 Position;
        public float Speed;
        public float Radius = 20f;
        public SpriteEffects Side = SpriteEffects.None; // Yeni: Bakış yönü

        public Enemy(Vector2 startPosition, float speed)
        {
            Position = startPosition;
            Speed = speed;
        }

        public void Update(Vector2 playerPos, float dt)
        {
            Vector2 direction = playerPos - Position;

            // Yön Kontrolü: Oyuncu soldaysa görseli çevir
            if (direction.X > 0)
                Side = SpriteEffects.FlipHorizontally;
            else
                Side = SpriteEffects.None;

            if (direction != Vector2.Zero) direction.Normalize();
            Position += direction * Speed * dt;
        }
    }

    public class ExperienceGem
    {
        public Vector2 Position;
        public int Value = 10; // Her elmas kaç XP verecek?
        public bool IsCollected = false;

        public ExperienceGem(Vector2 pos)
        {
            Position = pos;
        }
    }

}