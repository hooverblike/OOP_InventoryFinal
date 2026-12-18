using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SemesterProject
{
    internal class Location
    {
        public int LocationId { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public string Type { get; set; }

        public Location(string name, string address, string type, int locationId = 0)
        {
            LocationId = locationId;
            Name = name;
            Address = address;
            Type = type;
        }

        public override string ToString()
        {
            return $"Location: {Name}\nAddress: {Address}\nType: {Type}\n";
        }
    }

    internal class Office : Location
    {
        public string OfficeNumber { get; set; }
        public string FloorNumber { get; set; }

        public Office(string name, string address, string type, string officeNumber, string floorNumber, int locationId = 0)
            : base(name, address, type, locationId)
        {
            OfficeNumber = officeNumber;
            FloorNumber = floorNumber;
        }

        public override string ToString()
        {
            return $"{base.ToString()}Office Number: {OfficeNumber}\nFloor Number: {FloorNumber}\n";
        }
    }
}