using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MessengerApp.Api.Models;

namespace MessengerApp.Api.Data;

public class ApplicationDbContext : IdentityDbContext<User>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Server> Servers => Set<Server>();
    public DbSet<ServerMember> ServerMembers => Set<ServerMember>();
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<Message> Messages => Set<Message>();
    // УБРАНО: public DbSet<Role> Roles => Set<Role>(); ← конфликтует с IdentityDbContext
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<ChannelPermission> ChannelPermissions => Set<ChannelPermission>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<InviteLink> InviteLinks => Set<InviteLink>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<UserStatus> UserStatuses => Set<UserStatus>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Server - Owner
        builder.Entity<Server>()
            .HasOne(s => s.Owner)
            .WithMany()
            .HasForeignKey(s => s.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // ServerMember
        builder.Entity<ServerMember>()
            .HasIndex(sm => new { sm.UserId, sm.ServerId })
            .IsUnique();

        builder.Entity<ServerMember>()
            .HasOne(sm => sm.User)
            .WithMany(u => u.ServerMembers)
            .HasForeignKey(sm => sm.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ServerMember>()
            .HasOne(sm => sm.Server)
            .WithMany(s => s.Members)
            .HasForeignKey(sm => sm.ServerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Channel
        builder.Entity<Channel>()
            .HasOne(c => c.Server)
            .WithMany(s => s.Channels)
            .HasForeignKey(c => c.ServerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Message
        builder.Entity<Message>()
            .HasOne(m => m.Author)
            .WithMany(u => u.Messages)
            .HasForeignKey(m => m.AuthorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Message>()
            .HasOne(m => m.ReplyTo)
            .WithMany()
            .HasForeignKey(m => m.ReplyToId)
            .OnDelete(DeleteBehavior.SetNull);

        // Contact
        builder.Entity<Contact>()
            .HasOne(c => c.User)
            .WithMany(u => u.Contacts)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Contact>()
            .HasOne(c => c.ContactUser)
            .WithMany()
            .HasForeignKey(c => c.ContactUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Contact>()
            .HasIndex(c => new { c.UserId, c.ContactUserId })
            .IsUnique();

        // InviteLink
        builder.Entity<InviteLink>()
            .HasIndex(il => il.Code)
            .IsUnique();

        // DirectMessage
        builder.Entity<DirectMessage>()
            .HasOne(dm => dm.Sender)
            .WithMany()
            .HasForeignKey(dm => dm.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DirectMessage>()
            .HasOne(dm => dm.Receiver)
            .WithMany()
            .HasForeignKey(dm => dm.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UserBlock>()
           .HasOne(ub => ub.Blocker)
           .WithMany()
           .HasForeignKey(ub => ub.BlockerId)
           .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<UserBlock>()
            .HasOne(ub => ub.Blocked)
            .WithMany()
            .HasForeignKey(ub => ub.BlockedId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<UserBlock>()
            .HasIndex(ub => new { ub.BlockerId, ub.BlockedId })
            .IsUnique();

        // ✅ UserStatus
        builder.Entity<UserStatus>()
            .HasOne(us => us.User)
            .WithOne()
            .HasForeignKey<UserStatus>(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<UserStatus>()
            .HasIndex(us => us.UserId)
            .IsUnique();
    }
}