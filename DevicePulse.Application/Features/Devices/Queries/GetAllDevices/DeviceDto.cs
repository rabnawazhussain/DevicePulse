using DevicePulse.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevicePulse.Application.Features.Devices.Queries.GetAllDevices
{
    public class DeviceDto
    {
        public Guid DeviceId { get; set; }
        public string Name { get; set; }

        public AccelerationData Acceleration { get; set; }
        public BatteryData Battery { get; set; }
        public GpsData Gps { get; set; }


        public class AccelerationData { 
        
          public double AccelerationX  { get; set; }  
                         
          public double AccelerationY { get; set; }
                
          public double AccelerationZ { get; set; }

        }

        public class BatteryData { 
        public double BatteryLevel { get; set; }
        
        }

        public class GpsData
        {
            public double GpsLatitude { get; set; }
            public double GpsLongitude { get; set; }

        }

    }
}
