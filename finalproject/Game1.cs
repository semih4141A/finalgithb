using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Audio;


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

    float rotationAngle = 0f;
    float orbitRadius = 100f;
    float rotationSpeed = 3f;

    float knockbackPower = 500f;

    int swordDamage = 1;
    Color swordColor = Color.White;

    Vector2 playerKnockback = Vector2.Zero;
    float playerHitTimer = 0f;

    int mapWidth = 3000;
    int mapHeight = 3000;
    Texture2D doorTexture;
    Vector2 doorPosition;
    bool isBossActive = false;
    bool isDoorOpen = false;
    Enemy bossReference;

    Vector2 velocity = Vector2.Zero;
    float acceleration = 2000f;
    float friction = 10f;

    List<Enemy> enemies = new List<Enemy>();

    List<ExperienceGem> gems = new List<ExperienceGem>();
    Texture2D gemTexture;
    int playerXP = 0;
    int xpToNextLevel = 100;
    int playerHealth = 10;

    Texture2D pixelTexture;
    int killCount = 0;
    float playTime = 0f;
    int currentLevel = 0;
    Texture2D enemyTexture;
    float spawnTimer = 0f;
    float spawnInterval = 1.5f;
    float baseEnemySpeed = 150f;

    SpriteEffects playerSide = SpriteEffects.None;

    int swordCount = 1;
    List<Vector2> swordPositions = new List<Vector2>();
    KeyboardState previousKeyState = Keyboard.GetState();
    Random random = new Random();


    Song backgroundMusic;
    Song bossMusic;

    SoundEffect xpSound;
    SoundEffect swordSound;
    SoundEffect damageSound;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {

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
        xpSound = Content.Load<SoundEffect>("xpcollect");
        swordSound = Content.Load<SoundEffect>("swordsound");
        damageSound = Content.Load<SoundEffect>("getdamage");

        MediaPlayer.Volume = 0.5f;
        MediaPlayer.IsRepeating = true;

        MediaPlayer.Play(backgroundMusic);
        tilesX = mapWidth / backgroundTexture.Width + 1;
        tilesY = mapHeight / backgroundTexture.Height + 1;
        tileMap = new int[tilesX, tilesY];

        Random mapRnd = new Random();
        for (int i = 0; i < tilesX; i++)
        {
            for (int j = 0; j < tilesY; j++)
            {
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

    }

    protected override void Update(GameTime gameTime)
    {

        if (currentState == GameState.Playing)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            playTime += dt;

            if (playerHitTimer > 0)
                playerHitTimer -= dt;

            if (playerKnockback.Length() > 10f)
            {
                playerKnockback -= playerKnockback * 5f * dt;
            }
            else
            {
                playerKnockback = Vector2.Zero;
            }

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



            playerPosition.X = Math.Clamp(playerPosition.X, 0, mapWidth);
            playerPosition.Y = Math.Clamp(playerPosition.Y, 0, mapHeight);

            if (!isDoorOpen)
            {
                float distToDoor = Vector2.Distance(playerPosition, doorPosition);

                if (distToDoor < 250f)
                {
                    if (kState.IsKeyDown(Keys.E))
                    {
                        SpawnBoss();
                        isDoorOpen = true;
                    }
                }
            }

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

                int zHealth = 1;
                Color zColor = Color.White;

                if (currentLevel >= 10)
                {
                    zHealth = 5;
                    zColor = new Color(150, 255, 150);
                }


                else if (currentLevel >= 8)
                {
                    zHealth = 3;
                    zColor = new Color(60, 0, 0);
                }
                else if (currentLevel >= 4)
                {
                    zHealth = 2;
                    zColor = new Color(255, 150, 150);
                }

                int gHealth = 2;
                Color gColor = Color.White;

                if (currentLevel >= 10)
                {
                    gHealth = 5;
                    gColor = new Color(150, 150, 255);
                }

                else if (currentLevel >= 8)
                {
                    gHealth = 3;
                    gColor = Color.MediumPurple;
                }

                if (currentLevel >= 4 && random.Next(0, 100) < 30)
                {
                    enemies.Add(new Enemy(finalSpawnPos, baseEnemySpeed * 0.8f, gHealth, true, gColor));
                }
                else
                {
                    enemies.Add(new Enemy(finalSpawnPos, baseEnemySpeed, zHealth, false, zColor));
                }

                spawnTimer = 0;
            }

            foreach (var enemy in enemies)
            {
                enemy.Update(playerPosition, dt);
            }

            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                float hitDistance = enemies[e].IsBoss ? 75f : 30f;

                if (Vector2.Distance(playerPosition, enemies[e].Position) < hitDistance)
                {
                    if (playerHitTimer > 0) continue;

                    damageSound.Play(0.8f, 0f, 0f);

                    Vector2 pushDir = playerPosition - enemies[e].Position;
                    if (pushDir != Vector2.Zero) pushDir.Normalize();

                    if (enemies[e].IsBoss)
                    {
                        playerHealth -= 3;
                        playerHitTimer = 1.0f;

                        playerKnockback = pushDir * 1000f;
                    }
                    else
                    {
                        playerHealth -= 1;

                        playerHitTimer = 0.5f;

                        playerKnockback = pushDir * 400f;

                        enemies.RemoveAt(e);
                    }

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
                    for (float m = -0.2f; m <= 1.2f; m += 0.1f)
                    {
                        Vector2 checkPoint = swordPos + new Vector2(
                            MathF.Cos(rotationAngle) * (m * 80f),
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
                    if (enemies[e].HitTimer <= 0)
                    {
                        float randomPitch = (float)random.NextDouble() * 0.4f - 0.2f;
                        swordSound.Play(0.4f, randomPitch, 0f);
                        enemies[e].Health -= swordDamage;
                        enemies[e].HitTimer = 0.2f;

                        Vector2 knockDirection = enemies[e].Position - playerPosition;
                        if (knockDirection != Vector2.Zero) knockDirection.Normalize();

                        enemies[e].KnockbackVelocity = knockDirection * knockbackPower;

                        if (enemies[e].Health <= 0)
                        {
                            if (enemies[e].IsBoss)
                            {
                                isBossActive = false;
                                bossReference = null;

                                MediaPlayer.Stop();
                                MediaPlayer.Play(backgroundMusic);
                            }



                            gems.Add(new ExperienceGem(enemies[e].Position));
                            killCount++;
                            enemies.RemoveAt(e);
                        }
                    }

                    break;
                }

            }

            for (int g = gems.Count - 1; g >= 0; g--)
            {
                if (Vector2.Distance(playerPosition, gems[g].Position) < 80f)
                {
                    xpSound.Play(0.1f, 0f, 0f);
                    playerXP += gems[g].Value;
                    gems.RemoveAt(g);

                    if (playerXP >= xpToNextLevel)
                    {
                        currentLevel++;
                        currentState = GameState.LevelUp;
                        MediaPlayer.Volume = 0.2f;
                    }
                }
            }


        }

        else if (currentState == GameState.LevelUp)
        {
            KeyboardState kState = Keyboard.GetState();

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
                knockbackPower += 150f;
                ResetLevelUp();
            }

            if ((currentLevel == 7 || currentLevel == 11) &&
                kState.IsKeyUp(Keys.D4) && previousKeyState.IsKeyDown(Keys.D4))
            {
                swordDamage *= 2;

                if (swordDamage >= 4) swordColor = new Color(180, 100, 255);
                else if (swordDamage >= 2) swordColor = new Color(255, 100, 100);

                ResetLevelUp();
            }

            previousKeyState = kState;
        }

        else if (currentState == GameState.GameOver)
        {
            KeyboardState kState = Keyboard.GetState();
            if (kState.IsKeyDown(Keys.R))
            {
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

            playerHitTimer = 0f;
            playerKnockback = Vector2.Zero;
            enemies.Clear();
            gems.Clear();
            swordCount = 1;
            playerPosition = new Vector2(400, 240);
            swordDamage = 1;
            swordColor = Color.White;



            MediaPlayer.Stop();
            MediaPlayer.Play(backgroundMusic);

            isDoorOpen = false;

            isBossActive = false;
            bossReference = null;

            int padding = 400;
            int doorX = random.Next(padding, mapWidth - padding);
            int doorY = random.Next(padding, mapHeight - padding);
            doorPosition = new Vector2(doorX, doorY);

            currentState = GameState.Playing;
        }

        void ResetLevelUp()
        {
            spawnInterval *= 0.9f;
            baseEnemySpeed *= 1.1f;
            xpToNextLevel = (int)(xpToNextLevel * 1.15f);
            playerXP = 0;
            currentState = GameState.Playing;
            MediaPlayer.Volume = 0.5f;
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
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, transformMatrix: cameraTransform);

        Color groundTint = new Color(60, 60, 70);
        Vector2 origin = new Vector2(backgroundTexture.Width / 2f, backgroundTexture.Height / 2f);

        int visualPadding = 1000;

        for (int x = -visualPadding; x < mapWidth + visualPadding; x += backgroundTexture.Width)
        {
            for (int y = -visualPadding; y < mapHeight + visualPadding; y += backgroundTexture.Height)
            {
                int tx = x / backgroundTexture.Width;
                int ty = y / backgroundTexture.Height;

                SpriteEffects effects = SpriteEffects.None;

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
                else
                {
                    effects = SpriteEffects.None;
                }

                Vector2 drawPos = new Vector2((int)(x + origin.X), (int)(y + origin.Y));

                _spriteBatch.Draw(backgroundTexture, drawPos, null, groundTint, 0f, origin, 1.01f, effects, 0f);
            }
        }


        int overlap = 30;
        int stepSize = fenceTexture.Width - overlap;
        Vector2 fenceOrigin = new Vector2(fenceTexture.Width / 2f, fenceTexture.Height / 2f);

        for (int x = 0; x <= mapWidth; x += stepSize)
        {
            _spriteBatch.Draw(fenceTexture, new Vector2(x, 0), null, Color.White, 0f, fenceOrigin, 1f, SpriteEffects.None, 0f);

            _spriteBatch.Draw(fenceTexture, new Vector2(x, mapHeight), null, Color.White, 0f, fenceOrigin, 1f, SpriteEffects.None, 0f);
        }

        for (int y = 0; y <= mapHeight; y += stepSize)
        {
            _spriteBatch.Draw(fenceTexture, new Vector2(0, y), null, Color.White, MathHelper.PiOver2, fenceOrigin, 1f, SpriteEffects.None, 0f);

            _spriteBatch.Draw(fenceTexture, new Vector2(mapWidth, y), null, Color.White, MathHelper.PiOver2, fenceOrigin, 1f, SpriteEffects.None, 0f);
        }

        if (!isDoorOpen)
        {
            Vector2 doorOrigin = new Vector2(doorTexture.Width / 2, doorTexture.Height / 2);
            _spriteBatch.Draw(doorTexture, doorPosition, null, Color.White, 0f, doorOrigin, 2.0f, SpriteEffects.None, 0f);

            if (Vector2.Distance(playerPosition, doorPosition) < 250f)
            {
                string msg = "PRESS 'E' TO SUMMON BOSS";

                Vector2 textSize = gameFont.MeasureString(msg);

                float textX = doorPosition.X - (textSize.X / 2);

                float textY = doorPosition.Y - 120f;

                _spriteBatch.DrawString(gameFont, msg, new Vector2(textX, textY), Color.White);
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
            _spriteBatch.Draw(swordTexture, swordPositions[i], null, swordColor, rotationAngle + offset + 1.57f, swordOrigin, 0.3f, SpriteEffects.None, 0f);
            i++;
        }






        foreach (var enemy in enemies)
        {
            Vector2 enemyOrigin = new Vector2(enemyTexture.Width / 2, enemyTexture.Height / 2);

            Texture2D currentTex;

            SpriteEffects finalSide = enemy.Side;

            if (enemy.IsBoss)
            {
                currentTex = bossTexture;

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

            Color drawColor = enemy.HitTimer > 0 ? Color.Red : enemy.TintColor;

            _spriteBatch.Draw(currentTex, enemy.Position, null, drawColor,
                              0f, enemyOrigin, enemy.Scale, finalSide, 0f);
        }

        foreach (var gem in gems)
        {
            Vector2 gemOrigin = new Vector2(gemTexture.Width / 2, gemTexture.Height / 2);

            _spriteBatch.Draw(gemTexture, gem.Position, null, Color.White, 0f, gemOrigin, 0.1f, SpriteEffects.None, 0f);
        }



        _spriteBatch.End();

        _spriteBatch.Begin();
        if (currentState == GameState.Playing)
        {
            _spriteBatch.DrawString(gameFont, "HP: " + playerHealth, new Vector2(10, 10), Color.Red);
            _spriteBatch.DrawString(gameFont, "LEVEL: " + currentLevel, new Vector2(10, 40), Color.White);

            int barWidth = 400;
            int barHeight = 20;
            int screenWidth = GraphicsDevice.Viewport.Width;

            int barX = (screenWidth - barWidth) / 2;
            int barY = 20;

            Rectangle borderRect = new Rectangle(barX - 2, barY - 2, barWidth + 4, barHeight + 4);
            _spriteBatch.Draw(pixelTexture, borderRect, Color.White);

            Rectangle bgRect = new Rectangle(barX, barY, barWidth, barHeight);
            _spriteBatch.Draw(pixelTexture, bgRect, new Color(0, 0, 0, 150));

            float xpRatio = (float)playerXP / (float)xpToNextLevel;

            if (xpRatio > 1f) xpRatio = 1f;

            int fillWidth = (int)(barWidth * xpRatio);
            Rectangle fgRect = new Rectangle(barX, barY, fillWidth, barHeight);

            _spriteBatch.Draw(pixelTexture, fgRect, Color.Cyan);
        }

        if (currentState == GameState.LevelUp)
        {
            GraphicsDevice.Clear(Color.DarkSlateBlue);

            string menuText = "LEVEL UP!\n1 - Sword Count\n2 - Rotation Speed";

            if (currentLevel >= 4)
            {
                menuText += "\n3 - Knockback Power";
            }

            if (currentLevel == 7 || currentLevel == 11)
            {
                int nextDmg = swordDamage * 2;
                menuText += $"\n4 - DOUBLE DAMAGE (Dmg: {swordDamage} > {nextDmg})";
            }

            _spriteBatch.DrawString(gameFont, menuText, new Vector2(200, 200), Color.Yellow);
        }

        if (isBossActive && bossReference != null && bossReference.Health > 0)
        {
            int screenW = GraphicsDevice.Viewport.Width;
            int screenH = GraphicsDevice.Viewport.Height;

            int barWidth = 600;
            int barHeight = 30;

            int barX = (screenW - barWidth) / 2;
            int barY = screenH - 50;

            Rectangle bgRect = new Rectangle(barX - 2, barY - 2, barWidth + 4, barHeight + 4);
            _spriteBatch.Draw(pixelTexture, bgRect, Color.Black);

            float hpPercent = (float)bossReference.Health / (float)bossReference.MaxHealth;

            Rectangle fgRect = new Rectangle(barX, barY, (int)(barWidth * hpPercent), barHeight);
            _spriteBatch.Draw(pixelTexture, fgRect, Color.Red);

            string bossName = "THE GRIM REAPER";
            Vector2 nameSize = gameFont.MeasureString(bossName);
            _spriteBatch.DrawString(gameFont, bossName,
                new Vector2(screenW / 2 - nameSize.X / 2, barY - 25), Color.Red);
        }


        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private Vector2 GetRandomSpawnPosition()
    {
        Vector2 spawnPos = playerPosition;
        int side = random.Next(0, 4);

        float distance = 500f + (float)random.NextDouble() * 100f;
        float angle = (float)random.NextDouble() * MathF.PI * 2;

        return playerPosition + new Vector2(MathF.Cos(angle) * distance, MathF.Sin(angle) * distance);
    }

    void SpawnBoss()
    {
        isBossActive = true;


        Vector2 mapCenter = new Vector2(mapWidth / 2f, mapHeight / 2f);

        Vector2 spawnDirection = mapCenter - doorPosition;

        if (spawnDirection != Vector2.Zero)
        {
            spawnDirection.Normalize();
        }

        float safeDistance = 350f;
        Vector2 safeSpawnPos = doorPosition + (spawnDirection * safeDistance);


        Enemy boss = new Enemy(safeSpawnPos, 170f, 500, false, Color.White, 1.5f, true);

        enemies.Add(boss);
        bossReference = boss;

        MediaPlayer.Stop();
        MediaPlayer.Play(bossMusic);
    }




    public class Enemy
    {
        public Vector2 Position;
        public float Speed;
        public float Radius = 20f;
        public SpriteEffects Side = SpriteEffects.None;
        public int Health;
        public bool IsGhost;

        public Color TintColor;

        public float HitTimer = 0f;

        public float Scale = 0.4f;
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

        public Vector2 KnockbackVelocity = Vector2.Zero;

        public void Update(Vector2 playerPos, float dt)
        {

            if (HitTimer > 0)
                HitTimer -= dt;

            float resistance = IsBoss ? 10f : 1f;
            if (KnockbackVelocity.Length() > 10f)
                KnockbackVelocity -= KnockbackVelocity * 5f * resistance * dt;
            else
                KnockbackVelocity = Vector2.Zero;

            Vector2 direction = playerPos - Position;
            if (direction != Vector2.Zero) direction.Normalize();

            Position += (direction * Speed + KnockbackVelocity) * dt;

            if (direction.X > 0) Side = SpriteEffects.FlipHorizontally;
            else Side = SpriteEffects.None;
        }
    }
    public class ExperienceGem
    {
        public Vector2 Position;
        public int Value = 10;
        public bool IsCollected = false;

        public ExperienceGem(Vector2 pos)
        {
            Position = pos;
        }
    }

}