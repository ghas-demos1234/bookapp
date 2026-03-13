using System;
using System.IO;
using System.Linq;
using Xunit;
using BookApp.Services;
using BookApp.Models;

namespace BookApp.Tests
{
    public class BookCollectionTests : IDisposable
    {
        private readonly string _testFile;

        public BookCollectionTests()
        {
            _testFile = Path.Combine(Path.GetTempPath(), $"bookapp_tests_{Guid.NewGuid()}.json");
            if (File.Exists(_testFile)) File.Delete(_testFile);
        }

        public void Dispose()
        {
            try { if (File.Exists(_testFile)) File.Delete(_testFile); } catch { }
        }

        [Fact]
        public void AddingBooks_AddsAndPersists()
        {
            var col = new BookCollection(_testFile);
            Assert.Empty(col.ListBooks());

            col.AddBook("The Test", "Author A", 2020);
            var books = col.ListBooks();
            Assert.Single(books);
            Assert.Equal("The Test", books.First().Title);

            // Re-load from file to ensure persistence
            var reloaded = new BookCollection(_testFile);
            Assert.Single(reloaded.ListBooks());
            Assert.Equal("Author A", reloaded.ListBooks().First().Author);
        }

        [Fact]
        public void RemovingBooks_RemovesIfExists()
        {
            var col = new BookCollection(_testFile);
            col.AddBook("Removable", "Author B", 1999);
            Assert.Single(col.ListBooks());

            var removed = col.RemoveBook("Removable");
            Assert.True(removed);
            Assert.Empty(col.ListBooks());

            // Removing again should return false
            Assert.False(col.RemoveBook("Removable"));
        }

        [Fact]
        public void FindByTitle_IsCaseInsensitive()
        {
            var col = new BookCollection(_testFile);
            col.AddBook("Unique Title", "Author C", 2001);

            var found = col.FindBookByTitle("unique title");
            Assert.NotNull(found);
            Assert.Equal("Author C", found!.Author);

            Assert.Null(col.FindBookByTitle("No Such Title"));
        }

        [Fact]
        public void FindByAuthor_ReturnsAllMatches()
        {
            var col = new BookCollection(_testFile);
            col.AddBook("B1", "SameAuthor", 2010);
            col.AddBook("B2", "SameAuthor", 2011);
            col.AddBook("Other", "Different", 2012);

            var matches = col.FindByAuthor("sameauthor");
            Assert.Equal(2, matches.Count);
            Assert.All(matches, b => Assert.Equal("SameAuthor", b.Author));
        }

        [Fact]
        public void MarkAsRead_SetsFlagAndPersists()
        {
            var col = new BookCollection(_testFile);
            col.AddBook("ReadMe", "Author D", 1988);
            Assert.False(col.ListBooks().First().Read);

            var success = col.MarkAsRead("ReadMe");
            Assert.True(success);
            Assert.True(col.ListBooks().First().Read);

            // Persistence check
            var reloaded = new BookCollection(_testFile);
            Assert.True(reloaded.ListBooks().First().Read);
        }

        [Fact]
        public void EdgeCases_EmptyOrCorruptDataHandled()
        {
            // Create a corrupt file
            File.WriteAllText(_testFile, "not a json");
            var col = new BookCollection(_testFile);
            // Should start empty and not throw
            Assert.Empty(col.ListBooks());

            // Operations on empty collection should behave predictably
            Assert.False(col.RemoveBook("Nope"));
            Assert.Null(col.FindBookByTitle("Nope"));
            Assert.Empty(col.FindByAuthor("Nobody"));
            Assert.False(col.MarkAsRead("Nope"));
        }
    }
}
