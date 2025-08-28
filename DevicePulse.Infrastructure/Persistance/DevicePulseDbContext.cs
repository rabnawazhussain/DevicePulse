using DevicePulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevicePulse.Infrastructure.Persistance
{
    public class DevicePulseDbContext : DbContext
    {
         public DevicePulseDbContext(DbContextOptions<DevicePulseDbContext> options)
            : base(options)
        {
        }

        public DbSet<Device> Devices => Set<Device>();
        public DbSet<TelemetryReading> TelemetryReadings => Set<TelemetryReading>();
        public DbSet<DeviceEvent> DeviceEvents => Set<DeviceEvent>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---------- Devices ----------//

            var device = modelBuilder.Entity<Device>();
            device.ToTable("Devices");
            device.HasKey(d => d.DeviceId);
            device.Property(d => d.Name).HasMaxLength(256).IsRequired();

            //Backing fields for readonly collections

            //for telemetry readings
            device.Navigation(d => d.TelemetryReadings)
                .HasField("_telemetryReadings")
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            //for device events

            device.Navigation(d => d.Events)
                .HasField("_events")
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            //Relationships

            //with TelemetryReadings
            device.HasMany<TelemetryReading>(nameof(Device.TelemetryReadings))
                .WithOne()
                .HasForeignKey(tr => tr.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            //with DeviceEvents

            device.HasMany<DeviceEvent>(nameof(Device.Events))
                .WithOne()
                .HasForeignKey(de => de.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            // ----- Acceleration (only current values) -----

            device.OwnsOne(d => d.Acceleration, a =>
            {
                a.Property(p => p.X).HasColumnName("AccelerationX").IsRequired();
                a.Property(p => p.Y).HasColumnName("AccelerationY").IsRequired();
                a.Property(p => p.Z).HasColumnName("AccelerationZ").IsRequired();
            });
            // Ignore internal logic props for Acceleration
            modelBuilder.Entity<Device>()
                .OwnsOne(d => d.Acceleration)
                .Ignore(p => p.Old_X)
                .Ignore(p => p.Old_Y)
                .Ignore(p => p.Old_Z);

            // ----- Battery (only current values) -----

            device.OwnsOne(d => d.Battery, b =>
            {
                b.Property(p =>p.Level).HasColumnName("BatteryLevel").IsRequired();
            });

            // Ignore internal logic props for Battery

            modelBuilder.Entity<Device>()
                .OwnsOne(d => d.Battery)
                .Ignore(p => p._previousLevel);

            // ----- GPS (only current values) -----

            device.OwnsOne(d => d.Gps, g =>
            {
                g.Property(p => p.Latitude).HasColumnName("GpsLatitude").IsRequired();
                g.Property(p => p.Longitude).HasColumnName("GpsLongitude").IsRequired();
            });
            // Ignore internal logic props for GPS
            modelBuilder.Entity<Device>()
                .OwnsOne(d => d.Gps)
                .Ignore(p => p.PreviousLatitude)
                .Ignore(p => p.PreviousLongitude);


            // ---------- TelemetryReading ----------//

            var tele = modelBuilder.Entity<TelemetryReading>();
            tele.ToTable("TelemetryReadings");
            tele.HasKey(tr => new { tr.DeviceId , tr.Timestamp});

            tele.OwnsOne(tr => tr.Acceleration, a =>
            {
                a.Property(p => p.X).HasColumnName("AccelerationX").IsRequired();
                a.Property(p => p.Y).HasColumnName("AccelerationY").IsRequired();
                a.Property(p => p.Z).HasColumnName("AccelerationZ").IsRequired();
            });

            tele.OwnsOne(tr => tr.Battery, b =>
            {
                b.Property(p => p.Level).HasColumnName("BatteryLevel").IsRequired();
            });

            tele.OwnsOne(tr => tr.Gps, g =>
            {
                g.Property(p => p.Latitude).HasColumnName("GpsLatitude").IsRequired();
                g.Property(p => p.Longitude).HasColumnName("GpsLongitude").IsRequired();
            });

            tele.HasIndex(t => new { t.DeviceId, t.Timestamp }).HasDatabaseName("IX_Telemetry_Device_Time");

            // ---------- DeviceEvent ----------//
            
            var deviceEvent = modelBuilder.Entity<DeviceEvent>();
            var devEvent = deviceEvent.ToTable("DeviceEvents");
            devEvent.HasKey(de => new {de.DeviceId , de.OccurredAt });
            devEvent.Property(e => e.EventType).HasMaxLength(64);
            devEvent.Property(e => e.Description).HasMaxLength(512);
            devEvent.HasIndex(e => new { e.DeviceId, e.OccurredAt }).HasDatabaseName("IX_Events_Device_Time");


        }
    }
    
}

