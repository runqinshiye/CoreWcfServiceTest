namespace CommonDbHelper
{
    internal class DataSource
    {

        public DataSource(string name, string providerName, string connectionString, string memoNote)
        {
            this.Name = name;
            this.ProviderName = providerName;
            this.ConnectionString = connectionString;
            this.MemoNote = memoNote;
        }

        public string Name { get; set; }

        public string ProviderName { get; set; }

        public string ConnectionString { get; set; }

        public string MemoNote { get; set; }

    }
}
