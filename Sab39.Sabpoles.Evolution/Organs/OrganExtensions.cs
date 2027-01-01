namespace Sab39.Sabpoles.Evolution.Organs;

public static class OrganExtensions
{
    extension(IOrgan organ)
    {
        /// <summary>
        /// The organ this one is part of, then the one that's part of, and so on up to the <see cref="SabpoleBody"/>. Not this one itself.
        /// </summary>
        public IEnumerable<IOrgan> GetParents()
        {
            for (var parent = organ.Parent; parent is not null; parent = parent.Parent) yield return parent;
        }

        /// <summary>
        /// The body this organ is part of.
        /// </summary>
        public SabpoleBody GetBody() => organ.GetParents().OfType<SabpoleBody>().First();

        /// <summary>
        /// Every organ that's part of this one, however deeply, each before those that are part of it. Not this one itself.
        /// </summary>
        private IEnumerable<IOrgan> Descendants() => organ is SabpoleBody body ? body.Organs : organ.Children.SelectMany(child => child.Descendants().Prepend(child));

        /// <summary>
        /// The organ with this ID that's part of this one, however deeply, or null if there isn't one.
        /// </summary>
        public IOrgan? GetOrgan(OrganId id) => organ.Descendants().SingleOrDefault(descendant => descendant.Id == id);

        /// <summary>
        /// Every <typeparamref name="T"/> that's part of this organ, however deeply.
        /// </summary>
        public IEnumerable<T> GetOrgans<T>()
            where T : class, IOrgan
            => organ.Descendants().OfType<T>();

        /// <summary>
        /// The only <typeparamref name="T"/> that's part of this organ, however deeply, or null if there isn't one. More than one is an error.
        /// </summary>
        public T? GetOrgan<T>()
            where T : class, IOrgan
            => organ.GetOrgans<T>().SingleOrDefault();
    }
}
