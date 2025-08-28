using DevicePulse.Application.Contracts;
using DevicePulse.Domain.Entities;
using DevicePulse.Domain.ValueObjects;
using DevicePulse.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevicePulse.Infrastructure.Repositories
{
    public class EfDeviceRepository : IDeviceRepository
    {
        public DevicePulseDbContext _DbContext;
        public ILogger<DevicePulseDbContext> _logger;

        public EfDeviceRepository(DevicePulseDbContext dbContext, ILogger<DevicePulseDbContext> logger)
        {
            _DbContext = dbContext;
            _logger = logger;
        }
        public async Task SaveAsync(Device device)
        {
           var tracked = await _DbContext.Devices
                .Include(d => d.TelemetryReadings)
                .Include(d => d.Events)
                .FirstOrDefaultAsync(d => d.DeviceId == device.DeviceId);

            if (tracked == null)
            {
                _DbContext.Devices.Add(device);
            } else
            {
                tracked.Name = device.Name;

                tracked.Acceleration.Update(new AccelerationData
                {
                    X = device.Acceleration.X,
                    Y = device.Acceleration.Y,
                    Z = device.Acceleration.Z

                });

                tracked.Battery.Update(new BatteryData
                {
                    Level = device.Battery.Level
                });

                tracked.Gps.Update(new GpsData
                {
                    Latitude = device.Gps.Latitude,
                    Longitude = device.Gps.Longitude
                });

                // Sync TelemetryReadings (composite key DeviceId+Timestamp)

                var existingTelemetryByTime = tracked.TelemetryReadings.ToDictionary(t => t.Timestamp);
                foreach (var t in device.TelemetryReadings)
                {
                    if (!existingTelemetryByTime.ContainsKey(t.Timestamp))
                    {
                        // Use domain method to keep the "only last 10" cap consistent
                        tracked.AddTelemetryReading(new TelemetryReading(
                            t.DeviceId, t.Timestamp, t.Acceleration, t.Battery, t.Gps));
                    }
                    // else: already exists (same timestamp) -> ignore or update if you want
                }

                // Sync Events (use composite key DeviceId+OccurredAt+EventType)
                var existingEvents = tracked.Events
                    .ToDictionary(e => (e.OccurredAt, e.EventType));

                foreach (var e in device.Events)
                {
                    var key = (e.OccurredAt, e.EventType);
                    if (!existingEvents.ContainsKey(key))
                    {
                        tracked.AddEvent(new DeviceEvent(e.EventType, e.Description)
                        {
                            DeviceId = e.DeviceId,
                            OccurredAt = e.OccurredAt
                        });
                    }
                }
            }

            await _DbContext.SaveChangesAsync();
            _logger.LogInformation("[EfDeviceRepository] Saved device {DeviceId}. Telemetry: {T} Events: {E}",
                device.DeviceId, device.TelemetryReadings.Count, device.Events.Count);
        }

        public async Task<Device?> GetByDeviceIdAsync(Guid deviceId)
        {
            return await _DbContext.Devices
                .Include(d => d.TelemetryReadings)
                .Include(d => d.Events)
                .FirstOrDefaultAsync(d => d.DeviceId == deviceId);
        }
        public async Task<IEnumerable<Device>> GetAllAsync()
        {
           return await _DbContext.Devices
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<DeviceEvent>> GetEventsByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken)
        {
            return await _DbContext.DeviceEvents
                .Where(e => e.DeviceId == deviceId)
                .OrderByDescending(e => e.OccurredAt)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<TelemetryReading>> GetTelemetryByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken)
        {
            return await _DbContext.TelemetryReadings
                .Where(t => t.DeviceId == deviceId)
                .OrderByDescending(t => t.Timestamp)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }
    }
}
