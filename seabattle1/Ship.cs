namespace seabattle1 {
    public class Ship
    {
        public int Size { get; set; }
        public bool[] Hits { get; set; }
        public List<Point> Positions { get; set; }
        public bool IsCounted { get; set; }

        public bool IsSunk
        {
            get { return Hits.All(h => h); }
        }

        public Ship(int size)
        {
            Size = size;
            Hits = new bool[size];
            Positions = new List<Point>();
            IsCounted = false;
        }
    }
}
