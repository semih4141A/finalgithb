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

    Matrix cameraTransform = Matrix.Identity;
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    Texture2D playerTexture;
    Texture2D swordTexture;
    Vector2 playerPosition;

    Texture2D ghostTexture;

    float rotationAngle = 0f; // Kılıcın dönme açısı
    float orbitRadius = 100f; // Kılıcın karaktere uzaklığı
    float rotationSpeed = 3f; // Dönüş hızı

    float knockbackPower = 500f;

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
    Random random = new Random(); // Class-level random
    float ghostSpawnTimer = 0f; // Hayalet için ayrı timer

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
        ghostTexture = Content.Load<Texture2D>("ghost");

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

            // Kamera oyuncuyu takip etsin
            Vector2 screenCenter = new Vector2(GraphicsDevice.Viewport.Width / 2f, GraphicsDevice.Viewport.Height / 2f);
            cameraTransform = Matrix.CreateTranslation(screenCenter.X - playerPosition.X, screenCenter.Y - playerPosition.Y, 0);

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
                Vector2 finalSpawnPos = GetRandomSpawnPosition();

                // 1. ZOMBİ AYARLARI (Varsayılan)
                int zHealth = 1;
                Color zColor = Color.White;

                if (currentLevel >= 8)
                {
                    zHealth = 3;
                    // Taktik burada: Çok KOYU bir kırmızı (Bordo) veriyoruz.
                    // Hasar alınca "Color.Red" (Parlak) olacağı için fark çok net belli olur.
                    zColor = new Color(60, 0, 0);
                }
                else if (currentLevel >= 4)
                {
                    zHealth = 2;
                    zColor = new Color(255, 150, 150); // Açık Kırmızı (Level 4-7)
                }

                // 2. HAYALET AYARLARI (Varsayılan)
                int gHealth = 2;
                Color gColor = Color.White;

                if (currentLevel >= 8)
                {
                    gHealth = 3;
                    // Level 8 Hayaletler "Mor" ve daha korkunç olsun
                    gColor = Color.MediumPurple;
                }

                // 3. SPAWN KARARI (%30 Hayalet, %70 Zombi)
                // Hayaletler sadece Level 4 ve sonrasında gelmeye başlar
                if (currentLevel >= 4 && random.Next(0, 100) < 30)
                {
                    // Hayalet Ekle
                    enemies.Add(new Enemy(finalSpawnPos, baseEnemySpeed * 0.8f, gHealth, true, gColor));
                }
                else
                {
                    // Zombi Ekle
                    enemies.Add(new Enemy(finalSpawnPos, baseEnemySpeed, zHealth, false, zColor));
                }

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
                    // Sadece dokunulmazlık süresi bitmişse hasar ver
                    if (enemies[e].HitTimer <= 0)
                    {
                        enemies[e].Health--; // Can azalt
                        enemies[e].HitTimer = 0.2f; // 0.2 saniye dokunulmazlık ver (Tek yememesi için)

                        // GERİ İTME (KNOCKBACK) HESAPLAMA
                        Vector2 knockDirection = enemies[e].Position - playerPosition;
                        if (knockDirection != Vector2.Zero) knockDirection.Normalize();

                        // Düşmanı geriye fırlat
                        enemies[e].KnockbackVelocity = knockDirection * knockbackPower;

                        if (enemies[e].Health <= 0)
                        {
                            gems.Add(new ExperienceGem(enemies[e].Position));
                            killCount++;
                            enemies.RemoveAt(e);
                        }
                    }

                    // Bu break çok önemli, kılıcın aynı karede tekrar vurmasını engeller
                    break;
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

            if (currentLevel >= 4 && kState.IsKeyUp(Keys.D3) && previousKeyState.IsKeyDown(Keys.D3))
            {
                knockbackPower += 150f; // İtme gücünü artır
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
            playerHealth = 10;
            killCount = 0;
            playTime = 0f;
            currentLevel = 0;
            playerXP = 0;
            xpToNextLevel = 100;
            spawnInterval = 1.5f;
            baseEnemySpeed = 150f;
            rotationSpeed = 3f;
            ghostSpawnTimer = 0f;
            enemies.Clear();
            gems.Clear();
            swordCount = 1;
            playerPosition = new Vector2(400, 240); // Başlangıç pozisyonu

            currentState = GameState.Playing;
        }

        void ResetLevelUp()
        {
            // Difficulty increases after level up
            spawnInterval *= 0.9f; // Spawn daha sık
            baseEnemySpeed *= 1.1f; // Düşmanlar daha hızlı
            xpToNextLevel = (int)(xpToNextLevel * 1.15f); // Sonraki level için gereken XP artar
            playerXP = 0; // XP sıfırla
            currentState = GameState.Playing; // Oyuna dön
        }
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

            // Tek bir 'Texture2D' değişkeni üzerinden karar ver
            Texture2D currentTex = enemy.IsGhost ? ghostTexture : enemyTexture;

            _spriteBatch.Draw(currentTex, enemy.Position, null, Color.White,
                              0f, enemyOrigin, 0.4f, enemy.Side, 0f);
        }

        // Draw metodu içinde:
        foreach (var gem in gems)
        {
            Vector2 gemOrigin = new Vector2(gemTexture.Width / 2, gemTexture.Height / 2);

            // Buradaki 0.1f değerini elmas istediğin boyuta gelene kadar düşür (0.05f vb.)
            _spriteBatch.Draw(gemTexture, gem.Position, null, Color.White, 0f, gemOrigin, 0.1f, SpriteEffects.None, 0f);
        }

        foreach (var enemy in enemies)
        {
            Vector2 enemyOrigin = new Vector2(enemyTexture.Width / 2, enemyTexture.Height / 2);
            Texture2D currentTex = enemy.IsGhost ? ghostTexture : enemyTexture;

            // EĞER hasar almışsa Parlak Kırmızı (Red), 
            // DEĞİLSE kendi doğuş rengi (TintColor) olsun.
            Color drawColor = enemy.HitTimer > 0 ? Color.Red : enemy.TintColor;

            _spriteBatch.Draw(currentTex, enemy.Position, null, drawColor,
                              0f, enemyOrigin, 0.4f, enemy.Side, 0f);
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

            // 1. Önce değişkeni tanımlıyoruz (İşte eksik olan buydu!)
            string menuText = "LEVEL UP!\n1 - Sword Count\n2 - Rotation Speed";

            // 2. Eğer Level 4 ve üzeriyse metne yeni satır ekliyoruz
            if (currentLevel >= 4)
            {
                menuText += "\n3 - Knockback Power";
            }

            // 3. En sonda tek bir seferde bu değişkeni çizdiriyoruz
            _spriteBatch.DrawString(gameFont, menuText, new Vector2(200, 200), Color.Yellow);
        }


        _spriteBatch.End();

        // Debug: Kılıcın vuruş noktalarını beyaz kare yap (1x1 beyaz pixel texture'ın varsa)
        // Yoksa sadece kodu oku, mantığı anla:
        // Kılıcın ucuna küçük bir nokta çizdirerek "Acaba kılıç ucu nerede?" sorusunu çözebilirsin.
        base.Draw(gameTime);
    }

    private Vector2 GetRandomSpawnPosition()
    {
        Vector2 spawnPos = playerPosition;
        int side = random.Next(0, 4);

        // Rastgele bir açı ve mesafe kullanarak oyuncunun etrafında dairesel spawn yapalım
        // Bu yöntem hayalet ve zombilerin aynı koordinatta üst üste binmesini engeller
        float distance = 500f + (float)random.NextDouble() * 100f;
        float angle = (float)random.NextDouble() * MathF.PI * 2;

        return playerPosition + new Vector2(MathF.Cos(angle) * distance, MathF.Sin(angle) * distance);
    }

    public class Enemy
    {
        public Vector2 Position;
        public float Speed;
        public float Radius = 20f;
        public SpriteEffects Side = SpriteEffects.None;
        public int Health; // Yeni: Düşmanın canı
        public bool IsGhost; // Yeni: Hayalet mi zombi mi?

        public Color TintColor;

        public float HitTimer = 0f;

        public Enemy(Vector2 startPosition, float speed, int health, bool isGhost, Color tint)
        {
            Position = startPosition;
            Speed = speed;
            Health = health;
            IsGhost = isGhost;
            TintColor = tint;
        }

        public Vector2 KnockbackVelocity = Vector2.Zero; // İtme hızı

        public void Update(Vector2 playerPos, float dt)
        {

            if (HitTimer > 0)
                HitTimer -= dt;
            // 1. Önce itme kuvvetini sönümle (yavaş yavaş durdur)
            if (KnockbackVelocity.Length() > 10f)
                KnockbackVelocity -= KnockbackVelocity * 5f * dt;
            else
                KnockbackVelocity = Vector2.Zero;

            // 2. Normal hareket kodun
            Vector2 direction = playerPos - Position;
            if (direction != Vector2.Zero) direction.Normalize();

            // 3. POZİSYON GÜNCELLEME: Hem kendi hızı hem de itme hızı etkili olsun
            Position += (direction * Speed + KnockbackVelocity) * dt;

            // Yön kontrolü
            if (direction.X > 0) Side = SpriteEffects.FlipHorizontally;
            else Side = SpriteEffects.None;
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