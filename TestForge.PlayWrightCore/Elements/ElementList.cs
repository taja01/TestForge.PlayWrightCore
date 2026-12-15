using System.Diagnostics;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Helpers;

namespace TestForge.PlayWrightCore.Elements
{
    /// <summary>
    /// Provides access to locator-backed element wrappers. Each read is live by default;
    /// set <paramref name="cacheItems"/> to use an explicit snapshot until <see cref="Refresh"/> is called.
    /// </summary>
    public class ElementList<T>(ILocator rootLocator, Func<ILocator, T> factory, string listName = "Element List", bool cacheItems = false) where T : AbstractWebElementContainer
    {
        private List<T>? _cache;

        /// <summary>
        /// Wait until at least one element appears in the list
        /// </summary>
        public async Task WaitUntilNotEmptyAsync(int? timeout = null)
        {
            TestLogger.Debug($"Waiting for {listName} to have at least one element");
            await rootLocator.First.WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Attached,
                Timeout = timeout
            });
            TestLogger.Success($"{listName} has elements");
        }

        /// <summary>
        /// Get the count of elements in the list
        /// </summary>
        public async Task<int> CountAsync()
        {
            if (cacheItems && _cache != null)
            {
                TestLogger.Debug($"{listName} count (cached): {_cache.Count}");
                return _cache.Count;
            }

            var count = await rootLocator.CountAsync();
            TestLogger.Debug($"{listName} count: {count}");
            return count;
        }

        /// <summary>
        /// Get all elements as a list of T
        /// </summary>
        public async Task<List<T>> ItemsAsync()
        {
            if (cacheItems && _cache != null)
            {
                TestLogger.Debug($"Returning cached {listName} ({_cache.Count} items)");
                return _cache;
            }

            try
            {
                TestLogger.Debug($"Fetching all items from {listName}");

                // Get all locators
                var locators = await rootLocator.AllAsync();

                // Map them to custom wrapper T
                var elements = locators.Select(locator => factory(locator)).ToList();

                if (cacheItems)
                {
                    _cache = elements;
                }

                TestLogger.Success($"Fetched {elements.Count} items from {listName}");
                return elements;
            }
            catch (Exception ex)
            {
                TestLogger.Error($"Failed to fetch items from {listName}", ex);
                throw;
            }
        }

        /// <summary>
        /// Get element at specific index
        /// </summary>
        public async Task<T> GetAsync(int index)
        {
            if (cacheItems && _cache != null)
            {
                if (index >= _cache.Count || index < 0)
                {
                    throw new IndexOutOfRangeException($"Index {index} out of bounds for {listName} (count: {_cache.Count})");
                }
                TestLogger.Debug($"Returning cached item at index {index} from {listName}");
                return _cache[index];
            }

            TestLogger.Debug($"Getting item at index {index} from {listName}");
            return factory(rootLocator.Nth(index));
        }

        /// <summary>
        /// Get first element
        /// </summary>
        public async Task<T> FirstAsync()
        {
            TestLogger.Debug($"Getting first item from {listName}");
            return await GetAsync(0);
        }

        /// <summary>
        /// Get last element
        /// </summary>
        public async Task<T> LastAsync()
        {
            var count = await CountAsync();
            if (count == 0)
            {
                throw new InvalidOperationException($"{listName} is empty");
            }
            TestLogger.Debug($"Getting last item from {listName}");
            return await GetAsync(count - 1);
        }

        /// <summary>
        /// Clear cache to force refresh on next access
        /// </summary>
        public void Refresh()
        {
            TestLogger.Debug($"Refreshing cache for {listName}");
            _cache = null;
        }

        /// <summary>
        /// Check if list is empty
        /// </summary>
        public async Task<bool> IsEmptyAsync()
        {
            var count = await CountAsync();
            return count == 0;
        }

        /// <summary>
        /// Check if list has elements
        /// </summary>
        public async Task<bool> HasElementsAsync()
        {
            return !await IsEmptyAsync();
        }

        /// <summary>
        /// Filter elements based on a predicate
        /// </summary>
        public async Task<List<T>> FilterAsync(Func<T, Task<bool>> predicate)
        {
            var filtered = new List<T>();
            if (cacheItems)
            {
                var items = await ItemsAsync();
                foreach (var item in items)
                {
                    if (await predicate(item))
                    {
                        filtered.Add(item);
                    }
                }

                TestLogger.Debug($"Filtered {listName}: {filtered.Count} of {items.Count} items matched");
                return filtered;
            }

            var count = await rootLocator.CountAsync();
            for (var index = 0; index < count; index++)
            {
                var item = factory(rootLocator.Nth(index));
                if (await predicate(item))
                {
                    filtered.Add(item);
                }
            }

            TestLogger.Debug($"Filtered {listName}: {filtered.Count} of {count} items matched");
            return filtered;
        }

        /// <summary>
        /// Find first element matching predicate
        /// </summary>
        public async Task<T?> FindAsync(Func<T, Task<bool>> predicate)
        {
            if (cacheItems)
            {
                var cachedItems = await ItemsAsync();
                foreach (var item in cachedItems)
                {
                    if (await predicate(item))
                    {
                        return item;
                    }
                }

                return null;
            }

            var count = await rootLocator.CountAsync();
            for (var index = 0; index < count; index++)
            {
                var item = factory(rootLocator.Nth(index));
                if (await predicate(item))
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>
        /// Execute action on all elements
        /// </summary>
        public async Task ForEachAsync(Func<T, Task> action)
        {
            if (cacheItems)
            {
                var items = await ItemsAsync();
                TestLogger.Debug($"Executing action on {items.Count} items in {listName}");
                foreach (var item in items)
                {
                    await action(item);
                }

                return;
            }

            var count = await rootLocator.CountAsync();
            TestLogger.Debug($"Executing action on {count} items in {listName}");
            for (var index = 0; index < count; index++)
            {
                await action(factory(rootLocator.Nth(index)));
            }
        }

        /// <summary>
        /// Get all text contents from the list
        /// </summary>
        public async Task<List<string>> GetAllTextContentsAsync()
        {
            List<string> texts;
            if (cacheItems)
            {
                var items = await ItemsAsync();
                texts = new List<string>(items.Count);
                foreach (var item in items)
                {
                    texts.Add(await item.GetTextContentAsync());
                }
            }
            else
            {
                texts = (await rootLocator.AllTextContentsAsync()).ToList();
            }

            TestLogger.Debug($"Extracted {texts.Count} text values from {listName}");
            return texts;
        }

        /// <summary>
        /// Wait until list has specific count
        /// </summary>
        public async Task WaitForCountAsync(int expectedCount, int timeout = 30000, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(expectedCount);
            ArgumentOutOfRangeException.ThrowIfNegative(timeout);

            TestLogger.Debug($"Waiting for {listName} to have {expectedCount} elements");

            var stopwatch = Stopwatch.StartNew();
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Refresh();
                var count = await CountAsync();

                if (count == expectedCount)
                {
                    TestLogger.Success($"{listName} has {expectedCount} elements");
                    return;
                }

                var remainingMilliseconds = timeout - stopwatch.ElapsedMilliseconds;
                if (remainingMilliseconds <= 0)
                    throw new TimeoutException($"{listName} did not reach expected count of {expectedCount} within {timeout}ms");

                await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(500, remainingMilliseconds)), cancellationToken);
            }
        }

        /// <summary>
        /// Access element using indexer syntax
        /// </summary>
        public Task<T> this[int index] => GetAsync(index);
    }
}
