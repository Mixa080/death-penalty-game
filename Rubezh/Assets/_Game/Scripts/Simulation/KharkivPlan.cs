using System.Collections.Generic;

namespace Rubezh.Sim
{
    public enum PlanBuildingStyle { Generic, Apartment, Office, Retail, Civic, Hotel, Derzhprom, University, Damaged }
    public enum PlanRoadClass { Primary, Secondary, Tertiary, Residential, Pedestrian, Service }
    public enum PlanAreaKind { Plaza, Park }

    public sealed class PlanBuilding
    {
        public string Name;
        public PlanBuildingStyle Style;
        public float Height;
        public Vec2[] Points;
    }

    public sealed class PlanRoad
    {
        public string Name;
        public PlanRoadClass Class;
        public float Width;
        public Vec2[] Points;
    }

    public sealed class PlanArea
    {
        public string Name;
        public PlanAreaKind Kind;
        public Vec2[] Points;
    }

    /// <summary>
    /// Реальный центр Харькова: Майдан Свободи, Держпром и Харьковский университет.
    /// Координаты взяты из OpenStreetMap (ODbL), спроецированы в метры и обрезаны по карте 300×300.
    /// Для играбельности карта сжата и повёрнута незначительно; взаимное расположение объектов сохранено.
    /// </summary>
    public static class KharkivPlan
    {
        public const float Size = 300f;
        public static readonly Vec2 BlueSpawn = new Vec2(270.0f, 70.0f);
        public static readonly Vec2 RedSpawn = new Vec2(50.0f, 250.0f);
        public static readonly Vec2 CapturePoint = new Vec2(150.0f, 150.0f);

        public static readonly PlanBuilding[] Buildings =
        {
            new PlanBuilding {
                Name = "Держпром", Style = PlanBuildingStyle.Derzhprom, Height = 64.0f,
                Points = new[] { new Vec2(119.1f, 150.1f), new Vec2(117.8f, 148.8f), new Vec2(107.0f, 159.2f), new Vec2(106.5f, 158.7f), new Vec2(117.4f, 148.3f), new Vec2(114.2f, 145.1f), new Vec2(103.4f, 155.6f), new Vec2(102.9f, 155.1f), new Vec2(113.7f, 144.6f), new Vec2(112.4f, 143.3f), new Vec2(36.8f, 216.8f), new Vec2(38.1f, 218.1f), new Vec2(49.2f, 207.5f), new Vec2(49.5f, 207.9f), new Vec2(38.5f, 218.5f), new Vec2(41.9f, 221.9f), new Vec2(52.8f, 211.4f), new Vec2(53.2f, 211.9f), new Vec2(42.3f, 222.5f), new Vec2(43.6f, 223.8f) }
            },
            new PlanBuilding {
                Name = "Kharkiv Palace", Style = PlanBuildingStyle.Hotel, Height = 38.0f,
                Points = new[] { new Vec2(78.7f, 298.5f), new Vec2(74.5f, 292.9f), new Vec2(71.5f, 295.1f), new Vec2(70.7f, 298.5f) }
            },
            new PlanBuilding {
                Name = "Готель «Харків»", Style = PlanBuildingStyle.Hotel, Height = 25.6f,
                Points = new[] { new Vec2(93.6f, 253.6f), new Vec2(93.5f, 252.2f), new Vec2(110.0f, 248.8f), new Vec2(109.8f, 247.4f), new Vec2(153.0f, 238.4f), new Vec2(154.2f, 245.6f), new Vec2(153.5f, 245.8f), new Vec2(154.9f, 255.5f), new Vec2(130.7f, 259.9f), new Vec2(131.4f, 263.9f), new Vec2(134.3f, 271.9f), new Vec2(136.5f, 275.4f), new Vec2(142.6f, 280.2f), new Vec2(147.1f, 281.5f), new Vec2(154.3f, 280.8f), new Vec2(152.8f, 271.4f), new Vec2(157.1f, 270.5f), new Vec2(158.9f, 282.8f), new Vec2(159.6f, 284.3f), new Vec2(160.9f, 285.8f), new Vec2(163.1f, 287.0f), new Vec2(166.6f, 287.2f), new Vec2(170.0f, 285.2f), new Vec2(171.7f, 282.1f), new Vec2(171.8f, 280.0f), new Vec2(174.1f, 279.4f), new Vec2(173.1f, 275.5f), new Vec2(171.0f, 275.9f), new Vec2(164.9f, 236.0f), new Vec2(196.2f, 229.9f), new Vec2(197.2f, 236.8f), new Vec2(209.2f, 234.9f), new Vec2(203.9f, 207.5f), new Vec2(147.5f, 218.3f), new Vec2(107.1f, 227.1f), new Vec2(106.7f, 225.1f), new Vec2(93.5f, 227.8f), new Vec2(93.9f, 230.0f), new Vec2(82.0f, 232.7f), new Vec2(86.5f, 255.4f) }
            },
            new PlanBuilding {
                Name = "Харківський університет", Style = PlanBuildingStyle.University, Height = 20.0f,
                Points = new[] { new Vec2(172.9f, 103.2f), new Vec2(171.1f, 110.0f), new Vec2(278.1f, 136.9f), new Vec2(279.8f, 130.1f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Apartment, Height = 19.2f,
                Points = new[] { new Vec2(108.8f, 260.2f), new Vec2(109.9f, 259.6f), new Vec2(108.3f, 249.1f), new Vec2(110.0f, 248.8f), new Vec2(109.8f, 247.4f), new Vec2(113.7f, 246.6f), new Vec2(114.6f, 259.4f), new Vec2(116.7f, 260.4f), new Vec2(118.4f, 262.0f), new Vec2(119.9f, 261.0f), new Vec2(121.6f, 263.8f), new Vec2(120.2f, 264.8f), new Vec2(141.3f, 294.8f), new Vec2(142.6f, 293.8f), new Vec2(146.0f, 298.5f), new Vec2(126.0f, 298.5f), new Vec2(117.0f, 286.0f), new Vec2(114.0f, 288.4f), new Vec2(100.4f, 268.8f), new Vec2(99.9f, 266.3f), new Vec2(100.1f, 263.9f), new Vec2(101.5f, 261.0f), new Vec2(104.2f, 258.8f), new Vec2(106.9f, 257.7f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Office, Height = 19.2f,
                Points = new[] { new Vec2(203.9f, 207.5f), new Vec2(206.0f, 217.7f), new Vec2(230.8f, 213.1f), new Vec2(232.1f, 220.6f), new Vec2(242.5f, 218.4f), new Vec2(242.3f, 216.8f), new Vec2(260.7f, 213.1f), new Vec2(261.1f, 215.4f), new Vec2(270.2f, 213.4f), new Vec2(269.7f, 210.7f), new Vec2(280.7f, 208.9f), new Vec2(294.6f, 205.0f), new Vec2(290.6f, 190.8f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Retail, Height = 16.0f,
                Points = new[] { new Vec2(298.5f, 219.1f), new Vec2(294.6f, 205.0f), new Vec2(280.7f, 208.9f), new Vec2(283.1f, 217.4f), new Vec2(278.2f, 218.7f), new Vec2(289.9f, 260.7f), new Vec2(280.5f, 263.3f), new Vec2(284.5f, 277.4f), new Vec2(298.5f, 273.5f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Retail, Height = 12.0f,
                Points = new[] { new Vec2(143.7f, 63.9f), new Vec2(155.2f, 61.2f), new Vec2(153.9f, 55.5f), new Vec2(156.1f, 55.0f), new Vec2(153.6f, 44.4f), new Vec2(158.9f, 43.2f), new Vec2(158.0f, 39.6f), new Vec2(172.2f, 36.3f), new Vec2(170.0f, 26.8f), new Vec2(136.8f, 34.5f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Retail, Height = 12.0f,
                Points = new[] { new Vec2(179.2f, 1.5f), new Vec2(177.8f, 14.4f), new Vec2(190.3f, 15.7f), new Vec2(191.8f, 1.5f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Generic, Height = 12.0f,
                Points = new[] { new Vec2(23.8f, 58.2f), new Vec2(40.8f, 51.7f), new Vec2(33.6f, 33.1f), new Vec2(16.6f, 39.6f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Damaged, Height = 12.0f,
                Points = new[] { new Vec2(82.1f, 24.3f), new Vec2(65.6f, 38.7f), new Vec2(76.6f, 51.2f), new Vec2(93.0f, 36.9f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Retail, Height = 12.0f,
                Points = new[] { new Vec2(83.9f, 83.1f), new Vec2(70.1f, 85.7f), new Vec2(64.3f, 95.7f), new Vec2(66.9f, 109.5f), new Vec2(78.0f, 107.5f), new Vec2(76.1f, 97.4f), new Vec2(77.9f, 95.1f), new Vec2(85.9f, 93.7f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Damaged, Height = 12.0f,
                Points = new[] { new Vec2(1.5f, 96.3f), new Vec2(10.7f, 94.2f), new Vec2(6.5f, 75.6f), new Vec2(1.5f, 76.7f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Generic, Height = 12.0f,
                Points = new[] { new Vec2(203.6f, 247.8f), new Vec2(206.8f, 262.5f), new Vec2(204.9f, 262.9f), new Vec2(206.1f, 268.5f), new Vec2(197.3f, 270.4f), new Vec2(195.9f, 264.2f), new Vec2(192.4f, 265.0f), new Vec2(189.3f, 250.9f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Retail, Height = 6.4f,
                Points = new[] { new Vec2(272.5f, 298.5f), new Vec2(265.9f, 280.4f), new Vec2(233.2f, 292.4f), new Vec2(235.4f, 298.5f) }
            },
            new PlanBuilding {
                Name = "Університетський корпус", Style = PlanBuildingStyle.Civic, Height = 6.4f,
                Points = new[] { new Vec2(242.2f, 53.3f), new Vec2(245.1f, 66.4f), new Vec2(234.1f, 69.0f), new Vec2(232.6f, 63.6f), new Vec2(225.4f, 65.3f), new Vec2(226.5f, 70.5f), new Vec2(217.9f, 72.6f), new Vec2(214.2f, 57.6f), new Vec2(200.2f, 61.1f), new Vec2(204.2f, 76.1f), new Vec2(190.3f, 79.2f), new Vec2(192.8f, 90.8f), new Vec2(267.0f, 77.6f), new Vec2(250.3f, 6.2f), new Vec2(233.4f, 10.1f), new Vec2(233.7f, 11.3f), new Vec2(211.2f, 15.5f), new Vec2(210.5f, 11.8f), new Vec2(203.6f, 13.3f), new Vec2(204.1f, 16.2f), new Vec2(191.2f, 19.4f), new Vec2(191.4f, 20.1f), new Vec2(182.7f, 22.2f), new Vec2(185.3f, 35.4f), new Vec2(176.5f, 37.4f), new Vec2(179.5f, 48.5f), new Vec2(205.7f, 42.7f), new Vec2(203.2f, 31.2f), new Vec2(235.3f, 23.1f), new Vec2(238.4f, 36.1f), new Vec2(234.8f, 38.3f), new Vec2(233.1f, 40.9f), new Vec2(232.4f, 43.9f), new Vec2(232.7f, 47.0f), new Vec2(234.1f, 49.8f), new Vec2(236.3f, 52.0f), new Vec2(239.1f, 53.2f) }
            },
            new PlanBuilding {
                Name = "Кафедральний собор", Style = PlanBuildingStyle.Generic, Height = 6.4f,
                Points = new[] { new Vec2(250.6f, 216.8f), new Vec2(215.6f, 224.0f), new Vec2(218.4f, 237.1f), new Vec2(235.2f, 233.6f), new Vec2(236.9f, 241.5f), new Vec2(232.7f, 242.4f), new Vec2(229.1f, 247.5f), new Vec2(230.2f, 254.9f), new Vec2(235.9f, 258.0f), new Vec2(240.0f, 257.1f), new Vec2(243.6f, 273.4f), new Vec2(261.7f, 269.5f), new Vec2(257.4f, 249.5f), new Vec2(257.9f, 249.4f), new Vec2(255.7f, 239.3f), new Vec2(255.3f, 239.4f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Generic, Height = 4.5f,
                Points = new[] { new Vec2(104.9f, 88.6f), new Vec2(117.5f, 86.3f), new Vec2(116.8f, 82.5f), new Vec2(104.2f, 84.7f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Generic, Height = 4.5f,
                Points = new[] { new Vec2(51.2f, 293.0f), new Vec2(47.4f, 291.5f), new Vec2(46.1f, 289.9f), new Vec2(45.2f, 285.9f), new Vec2(45.8f, 283.9f), new Vec2(48.7f, 281.0f), new Vec2(52.7f, 280.5f), new Vec2(56.2f, 282.6f), new Vec2(57.7f, 286.3f), new Vec2(57.5f, 288.4f), new Vec2(55.2f, 291.8f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Generic, Height = 4.5f,
                Points = new[] { new Vec2(189.9f, 69.3f), new Vec2(188.1f, 61.4f), new Vec2(195.2f, 59.6f), new Vec2(196.9f, 67.6f) }
            },
            new PlanBuilding {
                Name = "", Style = PlanBuildingStyle.Retail, Height = 4.5f,
                Points = new[] { new Vec2(181.4f, 60.7f), new Vec2(178.1f, 45.8f), new Vec2(160.5f, 50.1f), new Vec2(163.5f, 64.5f) }
            },
        };

        public static readonly PlanRoad[] Roads =
        {
            new PlanRoad {
                Name = "вулиця Трінклера", Class = PlanRoadClass.Tertiary, Width = 8.0f,
                Points = new[] { new Vec2(98.2f, 299.5f), new Vec2(99.5f, 299.5f), new Vec2(63.0f, 247.5f), new Vec2(43.8f, 225.5f) }
            },
            new PlanRoad {
                Name = "майдан Свободи", Class = PlanRoadClass.Secondary, Width = 10.0f,
                Points = new[] { new Vec2(15.6f, 252.7f), new Vec2(30.7f, 237.4f), new Vec2(43.8f, 225.5f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(240.0f, 299.5f), new Vec2(238.2f, 285.7f), new Vec2(218.4f, 295.1f), new Vec2(220.5f, 299.5f) }
            },
            new PlanRoad {
                Name = "майдан Свободи", Class = PlanRoadClass.Secondary, Width = 10.0f,
                Points = new[] { new Vec2(299.5f, 165.1f), new Vec2(43.8f, 225.5f), new Vec2(59.8f, 214.9f), new Vec2(72.3f, 208.2f), new Vec2(299.5f, 163.8f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(292.1f, 299.5f), new Vec2(280.8f, 276.4f), new Vec2(288.4f, 289.0f), new Vec2(293.3f, 299.5f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(226.3f, 0.5f), new Vec2(199.2f, 6.6f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(159.5f, 299.5f), new Vec2(149.5f, 299.5f), new Vec2(138.6f, 284.8f), new Vec2(129.2f, 273.8f), new Vec2(125.0f, 266.9f), new Vec2(119.4f, 251.6f), new Vec2(150.2f, 244.8f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(280.8f, 276.4f), new Vec2(276.8f, 260.9f), new Vec2(285.0f, 256.5f), new Vec2(275.5f, 220.9f) }
            },
            new PlanRoad {
                Name = "майдан Свободи", Class = PlanRoadClass.Secondary, Width = 10.0f,
                Points = new[] { new Vec2(0.5f, 145.8f), new Vec2(299.5f, 81.6f) }
            },
            new PlanRoad {
                Name = "майдан Свободи", Class = PlanRoadClass.Secondary, Width = 10.0f,
                Points = new[] { new Vec2(0.5f, 267.7f), new Vec2(0.6f, 267.6f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(279.1f, 269.7f), new Vec2(250.0f, 274.8f), new Vec2(242.2f, 275.2f), new Vec2(235.5f, 269.0f), new Vec2(226.5f, 258.1f), new Vec2(223.1f, 239.2f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Pedestrian, Width = 5.0f,
                Points = new[] { new Vec2(263.2f, 182.2f), new Vec2(266.3f, 195.5f), new Vec2(156.5f, 216.5f), new Vec2(154.3f, 203.9f) }
            },
            new PlanRoad {
                Name = "", Class = PlanRoadClass.Service, Width = 4.5f,
                Points = new[] { new Vec2(171.6f, 299.5f), new Vec2(179.9f, 299.5f), new Vec2(185.8f, 294.6f), new Vec2(189.3f, 289.2f), new Vec2(189.7f, 282.3f), new Vec2(181.5f, 236.1f) }
            },
            new PlanRoad {
                Name = "майдан Свободи", Class = PlanRoadClass.Secondary, Width = 10.0f,
                Points = new[] { new Vec2(0.6f, 267.6f), new Vec2(9.2f, 258.8f), new Vec2(15.6f, 252.7f) }
            },
        };

        public static readonly PlanArea[] Areas =
        {
            new PlanArea {
                Name = "Майдан Свободи", Kind = PlanAreaKind.Plaza,
                Points = new[] { new Vec2(299.0f, 81.7f), new Vec2(1.0f, 145.7f), new Vec2(1.0f, 267.1f), new Vec2(30.7f, 237.4f), new Vec2(43.8f, 225.5f), new Vec2(59.8f, 214.9f), new Vec2(72.3f, 208.2f), new Vec2(299.0f, 163.9f) }
            },
            new PlanArea {
                Name = "Міський сад імені Тараса Шевченка", Kind = PlanAreaKind.Park,
                Points = new[] { new Vec2(1.5f, 1.5f), new Vec2(1.5f, 135.8f), new Vec2(60.1f, 125.0f), new Vec2(112.7f, 113.4f), new Vec2(298.5f, 75.6f), new Vec2(298.5f, 28.1f), new Vec2(292.3f, 1.5f) }
            },
        };
    }
}
