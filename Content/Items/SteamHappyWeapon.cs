using Microsoft.Xna.Framework;

using System;

using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace SteamHappyWeapons.Content.Items
{
    // =============================================================
    // STEAM HAPPY SUMMON WEAPON
    // =============================================================

    public class SteamHappy : ModItem
    {
        public override void AddRecipes()
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient(ItemID.GoldBar, 15);
            recipe.AddIngredient(ItemID.Topaz, 3);
            recipe.AddIngredient(ItemID.Wood, 20);
            recipe.AddTile(TileID.Anvils);
            recipe.Register();
        }

        public override void SetStaticDefaults()
        {
            ItemID.Sets.StaffMinionSlotsRequired[Type] = 1f;
        }

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;

            Item.damage = 8;
            Item.knockBack = 3f;
            Item.DamageType = DamageClass.Summon;

            Item.mana = 10;

            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Swing;

            Item.noMelee = true;
            Item.autoReuse = true;

            Item.UseSound = SoundID.Item44;

            Item.value = Item.buyPrice(gold: 3);
            Item.rare = ItemRarityID.Orange;

            Item.buffType =
                ModContent.BuffType<SteamHappyBuff>();

            Item.shoot =
                ModContent.ProjectileType<SteamHappyMinion>();

            Item.shootSpeed = 0f;
        }

        public override bool CanUseItem(Player player)
        {
            int minionType =
                ModContent.ProjectileType<SteamHappyMinion>();

            return player.ownedProjectileCounts[minionType] < 1;
        }

        public override bool Shoot(
            Player player,
            EntitySource_ItemUse_WithAmmo source,
            Vector2 position,
            Vector2 velocity,
            int type,
            int damage,
            float knockback)
        {
            player.AddBuff(Item.buffType, 2);

            if (player.whoAmI == Main.myPlayer &&
                player.ownedProjectileCounts[type] < 1)
            {
                int projectileIndex = Projectile.NewProjectile(
                    source,
                    player.Center,
                    Vector2.Zero,
                    type,
                    damage,
                    knockback,
                    player.whoAmI
                );

                if (projectileIndex >= 0 &&
                    projectileIndex < Main.maxProjectiles)
                {
                    Main.projectile[projectileIndex].originalDamage =
                        Item.damage;
                }
            }

            return false;
        }
    }


    // =============================================================
    // STEAM HAPPY BUFF
    // =============================================================

    public class SteamHappyBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.debuff[Type] = false;
        }

        public override void Update(
            Player player,
            ref int buffIndex)
        {
            int minionType =
                ModContent.ProjectileType<SteamHappyMinion>();

            if (player.ownedProjectileCounts[minionType] > 0)
            {
                player.buffTime[buffIndex] = 18000;
            }
            else
            {
                player.DelBuff(buffIndex);
            }
        }
    }


    // =============================================================
    // STEAM HAPPY MINION
    //
    // AI STATES:
    //
    // 0 = Orbit / Searching
    // 1 = Windup
    // 2 = Dash Attack
    // 3 = Recovery
    //
    // ai[0] = State
    // ai[1] = State timer
    // ai[2] = Target NPC during windup
    //        Dash duration during attack
    // =============================================================

    public class SteamHappyMinion : ModProjectile
    {
        private const float OrbitRadiusX = 105f;
        private const float OrbitRadiusY = 65f;
        private const float OrbitHeight = 45f;

        // Reduced normal flying speed.
        private const float OrbitSpeed = 8f;
        private const float OrbitInertia = 0.12f;

        // Reduced orbit rotation speed.
        private const float OrbitRotationSpeed = 0.025f;

        private const float TargetRange = 800f;
        private const float ForcedTargetRange = 1600f;

        private const int WindupDuration = 15;

        // Base dash speed before attack-speed scaling.
        private const float DashSpeed = 18f;

        private const float DashExtraDistance = 120f;

        private const int MinimumDashDuration = 8;
        private const int MaximumDashDuration = 40;

        private const int RecoveryDuration = 60;

        private const int HitCooldown = 45;

        private enum MinionState
        {
            Orbit = 0,
            Windup = 1,
            Dash = 2,
            Recovery = 3
        }

        private MinionState State
        {
            get => (MinionState)(int)Projectile.ai[0];
            set => Projectile.ai[0] = (float)value;
        }

        private int StateTimer
        {
            get => (int)Projectile.ai[1];
            set => Projectile.ai[1] = value;
        }

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;

            ProjectileID.Sets.MinionSacrificable[Type] = true;

            Main.projPet[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 38;
            Projectile.height = 38;

            Projectile.friendly = true;
            Projectile.hostile = false;

            Projectile.DamageType = DamageClass.Summon;

            Projectile.minion = true;
            Projectile.minionSlots = 1f;

            Projectile.penetrate = -1;

            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;

            Projectile.timeLeft = 2;

            Projectile.netImportant = true;

            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
        }

        // =========================================================
        // ATTACK SPEED
        // =========================================================

        private float GetScaledDashSpeed(Player player)
        {
            // Default attack speed multiplier is 1.0.
            //
            // 0.8 attack speed = 14.4 dash speed
            // 1.0 attack speed = 18 dash speed
            // 1.2 attack speed = 21.6 dash speed
            // 1.5 attack speed = 27 dash speed

            float attackSpeed =
                player.GetTotalAttackSpeed(DamageClass.Summon);

            attackSpeed = Math.Max(
                0.1f,
                attackSpeed
            );

            return DashSpeed * attackSpeed;
        }

        // =========================================================
        // MINION DAMAGE
        // =========================================================

        public override bool MinionContactDamage()
        {
            return State == MinionState.Dash;
        }

        public override bool? CanDamage()
        {
            return State == MinionState.Dash;
        }

        public override bool? CanCutTiles()
        {
            return false;
        }

        // =========================================================
        // STATE MANAGEMENT
        // =========================================================

        private void ChangeState(MinionState newState)
        {
            State = newState;
            StateTimer = 0;

            Projectile.netUpdate = true;
        }

        // =========================================================
        // MAIN AI
        // =========================================================

        public override void AI()
        {
            if (Projectile.owner < 0 ||
                Projectile.owner >= Main.maxPlayers)
            {
                Projectile.Kill();
                return;
            }

            Player player = Main.player[Projectile.owner];

            if (!player.active || player.dead)
            {
                player.ClearBuff(
                    ModContent.BuffType<SteamHappyBuff>()
                );

                Projectile.Kill();
                return;
            }

            if (!player.HasBuff(
                ModContent.BuffType<SteamHappyBuff>()))
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;

            switch (State)
            {
                case MinionState.Orbit:
                    UpdateOrbit(player);
                    break;

                case MinionState.Windup:
                    UpdateWindup();
                    break;

                case MinionState.Dash:
                    UpdateDash();
                    break;

                case MinionState.Recovery:
                    UpdateRecovery(player);
                    break;
            }

            UpdateFacing();
            SpawnMovementEffects();
        }

        private void UpdateFacing()
        {
            if (Math.Abs(Projectile.velocity.X) > 0.5f)
            {
                Projectile.spriteDirection =
                    Projectile.velocity.X >= 0f ? 1 : -1;
            }

            Projectile.rotation =
                Projectile.velocity.X * 0.025f;
        }

        // =========================================================
        // IDLE ORBIT
        // =========================================================

        private void UpdateOrbit(Player player)
        {
            MoveAroundPlayer(player);

            if (Projectile.owner != Main.myPlayer)
                return;

            NPC target = FindTarget(player);

            if (target == null)
                return;

            Projectile.ai[2] = target.whoAmI;

            ChangeState(MinionState.Windup);
        }

        private void MoveAroundPlayer(Player player)
        {
            float phase =
                (float)Main.GameUpdateCount *
                OrbitRotationSpeed +
                Projectile.whoAmI * 1.7f;

            Vector2 orbitOffset = new Vector2(
                MathF.Cos(phase) * OrbitRadiusX,
                MathF.Sin(phase) * OrbitRadiusY - OrbitHeight
            );

            Vector2 destination =
                player.Center + orbitOffset;

            MoveToward(
                destination,
                OrbitSpeed,
                OrbitInertia
            );
        }

        private void MoveToward(
            Vector2 destination,
            float maximumSpeed,
            float inertia)
        {
            Vector2 difference =
                destination - Projectile.Center;

            float distance = difference.Length();

            Vector2 desiredVelocity = Vector2.Zero;

            if (distance > 2f)
            {
                float speed = Math.Min(
                    maximumSpeed,
                    distance * 0.16f
                );

                desiredVelocity =
                    difference.SafeNormalize(Vector2.UnitX) * speed;
            }

            Projectile.velocity = Vector2.Lerp(
                Projectile.velocity,
                desiredVelocity,
                inertia
            );
        }

        // =========================================================
        // TARGET SEARCH
        // =========================================================

        private NPC FindTarget(Player player)
        {
            if (player.HasMinionAttackTargetNPC)
            {
                int targetIndex =
                    player.MinionAttackTargetNPC;

                if (targetIndex >= 0 &&
                    targetIndex < Main.maxNPCs)
                {
                    NPC forcedTarget =
                        Main.npc[targetIndex];

                    if (IsValidTarget(
                        forcedTarget,
                        ForcedTargetRange))
                    {
                        return forcedTarget;
                    }
                }
            }

            NPC bestTarget = null;

            float bestDistance =
                TargetRange * TargetRange;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];

                if (!IsValidTarget(npc, TargetRange))
                    continue;

                float distance =
                    Vector2.DistanceSquared(
                        Projectile.Center,
                        npc.Center
                    );

                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                bestTarget = npc;
            }

            return bestTarget;
        }

        private bool IsValidTarget(
            NPC npc,
            float maximumDistance)
        {
            if (!npc.active ||
                !npc.CanBeChasedBy(this))
            {
                return false;
            }

            if (Vector2.DistanceSquared(
                Projectile.Center,
                npc.Center) >
                maximumDistance * maximumDistance)
            {
                return false;
            }

            return Collision.CanHitLine(
                Projectile.position,
                Projectile.width,
                Projectile.height,
                npc.position,
                npc.width,
                npc.height
            );
        }

        // =========================================================
        // WINDUP
        // =========================================================

        private void UpdateWindup()
        {
            int targetIndex = (int)Projectile.ai[2];

            if (targetIndex < 0 ||
                targetIndex >= Main.maxNPCs)
            {
                ChangeState(MinionState.Orbit);
                return;
            }

            NPC target = Main.npc[targetIndex];

            if (!target.active ||
                !target.CanBeChasedBy(this))
            {
                ChangeState(MinionState.Orbit);
                return;
            }

            Projectile.velocity *= 0.65f;

            if (Projectile.velocity.LengthSquared() < 0.25f)
                Projectile.velocity = Vector2.Zero;

            for (int i = 0; i < 3; i++)
            {
                Dust dust = Dust.NewDustPerfect(
                    Projectile.Center +
                    Main.rand.NextVector2Circular(15f, 15f),
                    DustID.YellowTorch,
                    Main.rand.NextVector2Circular(2f, 2f),
                    100,
                    Color.Yellow,
                    Main.rand.NextFloat(1f, 1.5f)
                );

                dust.noGravity = true;
            }

            Lighting.AddLight(
                Projectile.Center,
                0.3f,
                0.5f,
                1f
            );

            StateTimer++;

            if (StateTimer >= WindupDuration &&
                Projectile.owner == Main.myPlayer)
            {
                BeginDash(target);
            }
        }

        // =========================================================
        // BEGIN DASH
        // =========================================================

        private void BeginDash(NPC target)
        {
            if (!target.active ||
                !target.CanBeChasedBy(this))
            {
                ChangeState(MinionState.Orbit);
                return;
            }

            Player player =
                Main.player[Projectile.owner];

            Vector2 difference =
                target.Center - Projectile.Center;

            float distance = difference.Length();

            Vector2 dashDirection =
                difference.SafeNormalize(Vector2.UnitX);

            // Calculate speed using the player's attack speed.
            float actualDashSpeed =
                GetScaledDashSpeed(player);

            float dashDistance =
                distance +
                Math.Max(target.width, target.height) * 0.5f +
                DashExtraDistance;

            // Higher attack speed also reduces the time needed
            // to complete the dash.
            int dashDuration = Math.Clamp(
                (int)Math.Ceiling(
                    dashDistance / actualDashSpeed
                ),
                MinimumDashDuration,
                MaximumDashDuration
            );

            // Lock the direction and scaled speed for this attack.
            // Projectile velocity synchronizes the dash speed.
            Projectile.velocity =
                dashDirection * actualDashSpeed;

            Projectile.ai[2] = dashDuration;

            ChangeState(MinionState.Dash);

            Projectile.netUpdate = true;

            // Dash launch particles.
            for (int i = 0; i < 12; i++)
            {
                Vector2 velocity =
                    -dashDirection *
                    Main.rand.NextFloat(2f, 7f);

                Dust dust = Dust.NewDustPerfect(
                    Projectile.Center,
                    DustID.YellowTorch,
                    velocity,
                    100,
                    Color.Yellow,
                    1.6f
                );

                dust.noGravity = true;
            }
        }

        // =========================================================
        // DASH ATTACK
        // =========================================================

        private void UpdateDash()
        {
            // Keep the original locked velocity.
            // Do not overwrite its speed: it already includes
            // the attack-speed multiplier from BeginDash.

            StateTimer++;

            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustPerfect(
                    Projectile.Center,
                    DustID.YellowTorch,
                    -Projectile.velocity * 0.12f,
                    100,
                    Color.Yellow,
                    Main.rand.NextFloat(1.2f, 2f)
                );

                dust.noGravity = true;
            }

            int dashDuration =
                Math.Max(1, (int)Projectile.ai[2]);

            if (StateTimer >= dashDuration &&
                Projectile.owner == Main.myPlayer)
            {
                Projectile.ai[2] = 0f;

                ChangeState(MinionState.Recovery);
            }
        }

        // =========================================================
        // RECOVERY
        // =========================================================

        private void UpdateRecovery(Player player)
        {
            MoveAroundPlayer(player);

            StateTimer++;

            if (StateTimer >= RecoveryDuration &&
                Projectile.owner == Main.myPlayer)
            {
                ChangeState(MinionState.Orbit);
            }
        }

        // =========================================================
        // VISUAL EFFECTS
        // =========================================================

        private void SpawnMovementEffects()
        {
            if (State == MinionState.Dash)
                return;

            if (Main.rand.NextBool(12))
            {
                Dust dust = Dust.NewDustPerfect(
                    Projectile.Center,
                    DustID.YellowTorch,
                    Main.rand.NextVector2Circular(0.8f, 0.8f),
                    150,
                    Color.Yellow,
                    0.8f
                );

                dust.noGravity = true;
            }
        }
    }
}