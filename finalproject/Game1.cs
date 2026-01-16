using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;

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

    Texture2D bossTexture;

    Texture2D fenceTexture;

    Texture2D backgroundTexture;

    int[,] tileMap;
    int tilesX, tilesY;
    Vector2 playerPosition;

    Texture2D ghostTexture;

    float rotationAngle = 0f; // Kılıcın dönme açısı
    float orbitRadius = 100f; // Kılıcın karaktere uzaklığı
    float rotationSpeed = 3f; // Dönüş hızı

    float knockbackPower = 500f;

    int swordDamage = 1;          // Kılıcın vuruş gücü (Başlangıçta 1)
    Color swordColor = Color.White;

    Vector2 playerKnockback = Vector2.Zero; // Oyuncunun savrulma hızı
    float playerHitTimer = 0f;

    // HARİTA VE BOSS DEĞİŞKENLERİ
    int mapWidth = 3000;  // Harita Genişliği
    int mapHeight = 3000; // Harita Yüksekliği
    Texture2D doorTexture;
    Vector2 doorPosition; // Kapı haritanın ortalarında olsun
    bool isBossActive = false; // Boss çıktı mı?
    bool isDoorOpen = false;   // Kapı açıldı mı?
    Enemy bossReference;       // Boss'un canını UI'da göstermek istersek diye referans

    Vector2 velocity = Vector2.Zero;
    float acceleration = 2000f;
    float friction = 10f;

    List<Enemy> enemies = new List<Enemy>();

    List<ExperienceGem> gems = new List<ExperienceGem>();
    Texture2D gemTexture; // MGCB Editor'den bir elmas görseli eklemeyi unutma
    int playerXP = 0;
    int xpToNextLevel = 100; // İlk seviye için gereken XP
    int playerHealth = 10;

    Texture2D pixelTexture; // Karakterin sağlığı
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

    Song backgroundMusic; // Normal oyun müziği
    Song bossMusic;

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
        doorTexture = Content.Load<Texture2D>("bossdoor");
        backgroundTexture = Content.Load<Texture2D>("ground");
        fenceTexture = Content.Load<Texture2D>("fence");
        bossTexture = Content.Load<Texture2D>("boss");
        backgroundMusic = Content.Load<Song>("bg_music");
        bossMusic = Content.Load<Song>("boss_music");

        // SES AYARI (0.0f ile 1.0f arası)
        MediaPlayer.Volume = 0.3f; // %30 Ses (Çok kafa ütülemesin)
        MediaPlayer.IsRepeating = true; // Müzik bitince başa sarsın

        // NORMAL MÜZİĞİ BAŞLAT
        MediaPlayer.Play(backgroundMusic);
        tilesX = mapWidth / backgroundTexture.Width + 1;
        tilesY = mapHeight / backgroundTexture.Height + 1;
        tileMap = new int[tilesX, tilesY];

        Random mapRnd = new Random();
        for (int i = 0; i < tilesX; i++)
        {
            for (int j = 0; j < tilesY; j++)
            {
                // Her kare için rastgele bir yön (0-3) belirleyip hafızaya atıyoruz
                tileMap[i, j] = mapRnd.Next(0, 4);
            }
        }


        playerPosition = new Vector2(400, 240);

        int padding = 400;
        int doorX = random.Next(padding, mapWidth - padding);
        int doorY = random.Next(padding, mapHeight - padding);

        doorPosition = new Vector2(doorX, doorY);

        pixelTexture = new Texture2D(GraphicsDevice, 1, 1);
        pixelTexture.SetData(new[] { Color.White });

        // TODO: use this.Content to load your game content here
    }

    protected override void Update(GameTime gameTime)
    {

        if (currentState == GameState.Playing)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            playTime += dt; // Zamanı takip et

            // --- OYUNCU FİZİĞİ VE HASAR SÜRESİ ---
            if (playerHitTimer > 0)
                playerHitTimer -= dt; // Süreyi azalt

            // Geri tepme (Knockback) sönümleme (Yavaş yavaş dursun)
            if (playerKnockback.Length() > 10f)
            {
                playerKnockback -= playerKnockback * 5f * dt; // Sürtünme
            }
            else
            {
                playerKnockback = Vector2.Zero;
            }

            // -------------------------------------
            KeyboardState kState = Keyboard.GetState();
            Vector2 input = Vector2.Zero;

            if (kState.IsKeyDown(Keys.W)) input.Y -= 1;
            if (kState.IsKeyDown(Keys.S)) input.Y += 1;
            if (kState.IsKeyDown(Keys.A)) { input.X -= 1; playerSide = SpriteEffects.FlipHorizontally; }
            if (kState.IsKeyDown(Keys.D)) { input.X += 1; playerSide = SpriteEffects.None; }

            if (input != Vector2.Zero) input.Normalize();

            velocity += input * acceleration * dt;
            playerPosition += (velocity + playerKnockback) * dt;
            velocity -= velocity * friction * dt;

            int borderPadding = 40;

            playerPosition.X = Math.Clamp(playerPosition.X, 0, mapWidth);
            playerPosition.Y = Math.Clamp(playerPosition.Y, 0, mapHeight);

            // 2. BOSS KAPISI MANTIĞI
            if (!isDoorOpen) // Kapı henüz açılmadıysa
            {
                float distToDoor = Vector2.Distance(playerPosition, doorPosition);

                // Kapıya 150 birim yaklaştıysan ve E'ye bastıysan
                if (distToDoor < 150f)
                {

                    if (kState.IsKeyDown(Keys.E))
                    {
                        SpawnBoss(); // Boss'u çağır
                        isDoorOpen = true; // Kapıyı yok et/aç
                    }
                }
            }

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

                if (currentLevel >= 10)
                {
                    zHealth = 5;
                    zColor = new Color(150, 255, 150); // Açık Yeşil
                }


                else if (currentLevel >= 8)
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

                if (currentLevel >= 10)
                {
                    gHealth = 5;
                    gColor = new Color(150, 150, 255); // Açık Mavi
                }

                else if (currentLevel >= 8)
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
            // --- DÜŞMAN - OYUNCU ÇARPIŞMASI (GÜNCELLENDİ) ---
            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                // 1. İSTEK: Boss'un vuruş alanı (Hitbox) büyütüldü
                // Eskiden 45f idi, şimdi 75f yaptık. Artık içine girmeden sana vurabilir.
                // Normal zombiler için de 25f'ten 30f'e çıkardık, temas daha net olsun.
                float hitDistance = enemies[e].IsBoss ? 75f : 30f;

                if (Vector2.Distance(playerPosition, enemies[e].Position) < hitDistance)
                {
                    // Hasar aldıysak (zaten kırmızıysak) tekrar vuramasınlar (Dokunulmazlık süresi)
                    if (playerHitTimer > 0) continue;

                    Vector2 pushDir = playerPosition - enemies[e].Position;
                    if (pushDir != Vector2.Zero) pushDir.Normalize();

                    // SENARYO A: Çarpan Kişi BOSS ise
                    if (enemies[e].IsBoss)
                    {
                        playerHealth -= 3;       // 3 Can gider
                        playerHitTimer = 1.0f;   // 1 saniye kırmızı kalırsın

                        // Boss çok güçlü iter (1000 gücünde)
                        playerKnockback = pushDir * 1000f;
                    }
                    // SENARYO B: Çarpan Kişi Normal Zombi ise
                    else
                    {
                        playerHealth -= 1;       // 1 Can gider

                        // 2. İSTEK: Zombi vurunca da Kırmızı ol ve Geri Tep
                        playerHitTimer = 0.5f;   // Yarım saniye kırmızı kal (Boss'tan daha kısa)

                        // Zombi az iter (400 gücünde - Boss'un yarısından az)
                        playerKnockback = pushDir * 400f;

                        // Zombi intihar saldırısı yaptığı için yok olur
                        enemies.RemoveAt(e);
                    }

                    // Oyun Bitti Kontrolü
                    if (playerHealth <= 0)
                    {
                        currentState = GameState.GameOver;
                        MediaPlayer.Stop();
                    }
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
                        enemies[e].Health -= swordDamage; // Can azalt
                        enemies[e].HitTimer = 0.2f; // 0.2 saniye dokunulmazlık ver (Tek yememesi için)

                        // GERİ İTME (KNOCKBACK) HESAPLAMA
                        Vector2 knockDirection = enemies[e].Position - playerPosition;
                        if (knockDirection != Vector2.Zero) knockDirection.Normalize();

                        // Düşmanı geriye fırlat
                        enemies[e].KnockbackVelocity = knockDirection * knockbackPower;

                        if (enemies[e].Health <= 0)
                        {
                            if (enemies[e].IsBoss)
                            {
                                isBossActive = false; // Boss öldü
                                bossReference = null;

                                // Boss müziğini durdur, normal müziğe geri dön
                                MediaPlayer.Stop();
                                MediaPlayer.Play(backgroundMusic);
                            }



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

            if ((currentLevel == 7 || currentLevel == 11) &&
                kState.IsKeyUp(Keys.D4) && previousKeyState.IsKeyDown(Keys.D4))
            {
                swordDamage *= 2; // Mevcut hasarı 2 ile çarp

                // Rengi hasara göre ayarla
                if (swordDamage >= 4) swordColor = new Color(180, 100, 255); // Mor
                else if (swordDamage >= 2) swordColor = new Color(255, 100, 100); // Kırmızı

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
            playerHitTimer = 0f;
            playerKnockback = Vector2.Zero;
            enemies.Clear();
            gems.Clear();
            swordCount = 1;
            playerPosition = new Vector2(400, 240);
            swordDamage = 1;            // Hasarı 1'e düşür
            swordColor = Color.White;   // Rengi beyaza çevir



            MediaPlayer.Stop();
            MediaPlayer.Play(backgroundMusic);

            isDoorOpen = false;

            // 2. Boss aktifse onu da iptal et
            isBossActive = false;
            bossReference = null;

            // 3. Kapıyı haritanın yeni bir yerine ışınla (LoadContent'teki kodun aynısı)
            int padding = 400; // Kenarlardan boşluk
            int doorX = random.Next(padding, mapWidth - padding);
            int doorY = random.Next(padding, mapHeight - padding);
            doorPosition = new Vector2(doorX, doorY); // Başlangıç pozisyonu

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

        GraphicsDevice.Clear(Color.Black);
        // Çizimi başlat
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, transformMatrix: cameraTransform);

        // --- 1. ZEMİNİ DAHA GENİŞ ÇİZ (Padding Ekle) ---
        Color groundTint = new Color(60, 60, 70);
        Vector2 origin = new Vector2(backgroundTexture.Width / 2f, backgroundTexture.Height / 2f);

        // Haritanın 1000 piksel dışından başlayıp 1000 piksel fazlasına kadar çiziyoruz
        int visualPadding = 1000;

        for (int x = -visualPadding; x < mapWidth + visualPadding; x += backgroundTexture.Width)
        {
            for (int y = -visualPadding; y < mapHeight + visualPadding; y += backgroundTexture.Height)
            {
                // Koordinatları hesapla
                int tx = x / backgroundTexture.Width;
                int ty = y / backgroundTexture.Height;

                SpriteEffects effects = SpriteEffects.None;

                // EĞER bu kare harita sınırlarımızın (0-3000) İÇİNDEYSE -> Hafızadaki yönü kullan
                if (tx >= 0 && tx < tilesX && ty >= 0 && ty < tilesY)
                {
                    int flipType = tileMap[tx, ty];
                    switch (flipType)
                    {
                        case 1: effects = SpriteEffects.FlipHorizontally; break;
                        case 2: effects = SpriteEffects.FlipVertically; break;
                        case 3: effects = SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically; break;
                    }
                }
                // EĞER DIŞINDAYSA -> Düz çiz (Hata vermemesi için)
                else
                {
                    effects = SpriteEffects.None;
                }

                Vector2 drawPos = new Vector2((int)(x + origin.X), (int)(y + origin.Y));

                _spriteBatch.Draw(backgroundTexture, drawPos, null, groundTint, 0f, origin, 1.01f, effects, 0f);
            }
        }

        // --- 2. ÇİTLERİ ÇİZ (KESİŞİM VERSİYONU) ---

        int overlap = 30; // Senin bulduğun ideal ayar
        int stepSize = fenceTexture.Width - overlap; // Adım aralığı
        Vector2 fenceOrigin = new Vector2(fenceTexture.Width / 2f, fenceTexture.Height / 2f);

        // --- YATAY DUVARLAR (ÜST ve ALT) ---
        // X=0'dan başlayıp mapWidth'e kadar gidiyoruz.
        // Böylece köşede dikey duvarla tam üst üste binecek.
        for (int x = 0; x <= mapWidth; x += stepSize)
        {
            // Üst Duvar
            _spriteBatch.Draw(fenceTexture, new Vector2(x, 0), null, Color.White, 0f, fenceOrigin, 1f, SpriteEffects.None, 0f);

            // Alt Duvar
            _spriteBatch.Draw(fenceTexture, new Vector2(x, mapHeight), null, Color.White, 0f, fenceOrigin, 1f, SpriteEffects.None, 0f);
        }

        // --- DİKEY DUVARLAR (SOL ve SAĞ) ---
        // Y=0'dan başlayıp mapHeight'e kadar gidiyoruz.
        for (int y = 0; y <= mapHeight; y += stepSize)
        {
            // Sol Duvar
            _spriteBatch.Draw(fenceTexture, new Vector2(0, y), null, Color.White, MathHelper.PiOver2, fenceOrigin, 1f, SpriteEffects.None, 0f);

            // Sağ Duvar
            _spriteBatch.Draw(fenceTexture, new Vector2(mapWidth, y), null, Color.White, MathHelper.PiOver2, fenceOrigin, 1f, SpriteEffects.None, 0f);
        }
        // 1. Kapıyı Çiz (Eğer açılmadıysa)
        if (!isDoorOpen)
        {
            Vector2 doorOrigin = new Vector2(doorTexture.Width / 2, doorTexture.Height / 2);
            // Kapıyı biraz büyük çizelim (2.0f scale)
            _spriteBatch.Draw(doorTexture, doorPosition, null, Color.White, 0f, doorOrigin, 2.0f, SpriteEffects.None, 0f);

            // 2. Eğer yakındaysak "E" yazısını Kapının Üzerine Çiz
            if (Vector2.Distance(playerPosition, doorPosition) < 150f)
            {
                _spriteBatch.DrawString(gameFont, "PRESS 'E' TO SUMMON BOSS", doorPosition - new Vector2(40, 80), Color.White);
            }
        }

        Vector2 playerOrigin = new Vector2(playerTexture.Width / 2, playerTexture.Height / 2);

        Color playerColor = playerHitTimer > 0 ? Color.Red : Color.White;

        _spriteBatch.Draw(playerTexture, playerPosition, null, playerColor, 0f, playerOrigin, 0.5f, playerSide, 0f);

        Vector2 swordOrigin = new Vector2(swordTexture.Width / 2, swordTexture.Height / 2);

        int i = 0;
        foreach (Vector2 pos in swordPositions)
        {
            float offset = (MathF.PI * 2 / swordCount) * i;
            // Draw içinde kılıç çizimi:
            _spriteBatch.Draw(swordTexture, swordPositions[i], null, swordColor, rotationAngle + offset + 1.57f, swordOrigin, 0.3f, SpriteEffects.None, 0f);
            i++;
        }






        // ... Düşman Çizim Döngüsü (Güncellendi) ...
        foreach (var enemy in enemies)
        {
            Vector2 enemyOrigin = new Vector2(enemyTexture.Width / 2, enemyTexture.Height / 2);

            // --- BURAYI DEĞİŞTİRİYORUZ ---
            // Hangi resmi çizeceğimize karar veriyoruz:
            Texture2D currentTex;

            SpriteEffects finalSide = enemy.Side;

            if (enemy.IsBoss)
            {
                currentTex = bossTexture; // Eğer Boss ise yeni yüklediğimiz resmi kullan

                // Boss resminin merkezi farklı olabilir, o yüzden onun merkezini alalım
                enemyOrigin = new Vector2(bossTexture.Width / 2, bossTexture.Height / 2);

                if (enemy.Side == SpriteEffects.None)
                    finalSide = SpriteEffects.FlipHorizontally;
                else
                    finalSide = SpriteEffects.None;
            }
            else if (enemy.IsGhost)
            {
                currentTex = ghostTexture;
            }
            else
            {
                currentTex = enemyTexture;
            }
            // -----------------------------

            // Renk Ayarı: Hasar almışsa KIRMIZI, değilse kendi rengi
            Color drawColor = enemy.HitTimer > 0 ? Color.Red : enemy.TintColor;

            _spriteBatch.Draw(currentTex, enemy.Position, null, drawColor,
                              0f, enemyOrigin, enemy.Scale, finalSide, 0f);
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

            // 1. Önce değişkeni tanımlıyoruz (İşte eksik olan buydu!)
            string menuText = "LEVEL UP!\n1 - Sword Count\n2 - Rotation Speed";

            // 2. Eğer Level 4 ve üzeriyse metne yeni satır ekliyoruz
            if (currentLevel >= 4)
            {
                menuText += "\n3 - Knockback Power";
            }

            if (currentLevel == 7 || currentLevel == 11)
            {
                // Bir sonraki hasarın ne olacağını da gösterelim
                int nextDmg = swordDamage * 2;
                menuText += $"\n4 - DOUBLE DAMAGE (Dmg: {swordDamage} > {nextDmg})";
            }

            // 3. En sonda tek bir seferde bu değişkeni çizdiriyoruz
            _spriteBatch.DrawString(gameFont, menuText, new Vector2(200, 200), Color.Yellow);
        }

        if (isBossActive && bossReference != null && bossReference.Health > 0)
        {
            // Ekranın genişliği ve yüksekliği
            int screenW = GraphicsDevice.Viewport.Width;
            int screenH = GraphicsDevice.Viewport.Height;

            // Barın Boyutları
            int barWidth = 600; // Genişlik
            int barHeight = 30; // Yükseklik

            // Barı ekranın altına ortala
            int barX = (screenW - barWidth) / 2;
            int barY = screenH - 50;

            // 1. ARKA PLAN (Siyah Çerçeve)
            // Biraz daha büyük çiziyoruz ki çerçeve gibi dursun
            Rectangle bgRect = new Rectangle(barX - 2, barY - 2, barWidth + 4, barHeight + 4);
            _spriteBatch.Draw(pixelTexture, bgRect, Color.Black);

            // 2. CAN HESAPLAMA
            // (float) koymazsak tam sayı bölmesi yapar ve sonuç hep 0 çıkar!
            float hpPercent = (float)bossReference.Health / (float)bossReference.MaxHealth;

            // 3. CAN BARI (Kırmızı)
            // Genişliği can yüzdesine göre çarpıyoruz
            Rectangle fgRect = new Rectangle(barX, barY, (int)(barWidth * hpPercent), barHeight);
            _spriteBatch.Draw(pixelTexture, fgRect, Color.Red);

            // 4. BOSS İSMİ (Opsiyonel - Barın üstüne yazar)
            string bossName = "THE DEATH KNIGHT";
            Vector2 nameSize = gameFont.MeasureString(bossName);
            _spriteBatch.DrawString(gameFont, bossName,
                new Vector2(screenW / 2 - nameSize.X / 2, barY - 25), Color.Red);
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

    void SpawnBoss()
    {
        isBossActive = true;

        // --- GÜVENLİ DOĞMA NOKTASI HESAPLAMA ---

        // 1. Haritanın tam orta noktasını buluyoruz
        Vector2 mapCenter = new Vector2(mapWidth / 2f, mapHeight / 2f);

        // 2. Kapıdan haritanın ortasına doğru bakan yönü (vektörü) buluyoruz
        // (Böylece Boss asla duvarın içinde doğmaz, hep içeri doğru doğar)
        Vector2 spawnDirection = mapCenter - doorPosition;

        // Yönü normalize et (Uzunluğunu 1 yap ki çarpma işlemi düzgün olsun)
        if (spawnDirection != Vector2.Zero)
        {
            spawnDirection.Normalize();
        }

        // 3. Boss'u kapıdan 350 piksel öteye koyuyoruz
        float safeDistance = 350f;
        Vector2 safeSpawnPos = doorPosition + (spawnDirection * safeDistance);

        // ----------------------------------------

        // Artık 'doorPosition' yerine 'safeSpawnPos' kullanıyoruz
        Enemy boss = new Enemy(safeSpawnPos, 170f, 500, false, Color.White, 1.5f, true);

        enemies.Add(boss);
        bossReference = boss;

        MediaPlayer.Stop(); // Öncekini durdur
        MediaPlayer.Play(bossMusic);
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

        public float Scale = 0.4f; // Varsayılan boyut (Zombiler için)
        public bool IsBoss = false;

        public int MaxHealth;

        public Enemy(Vector2 startPosition, float speed, int health, bool isGhost, Color tint, float scale = 0.4f, bool isBoss = false)
        {
            Position = startPosition;
            Speed = speed;
            Health = health;
            IsGhost = isGhost;
            TintColor = tint;
            Scale = scale;
            IsBoss = isBoss;
            MaxHealth = health;
        }

        public Vector2 KnockbackVelocity = Vector2.Zero; // İtme hızı

        public void Update(Vector2 playerPos, float dt)
        {

            if (HitTimer > 0)
                HitTimer -= dt;

            float resistance = IsBoss ? 10f : 1f;
            // 1. Önce itme kuvvetini sönümle (yavaş yavaş durdur)
            if (KnockbackVelocity.Length() > 10f)
                KnockbackVelocity -= KnockbackVelocity * 5f * resistance * dt;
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