## ExplainTests.md

#### This is an explanation of what each test does when you run the automated tests on the application


CardServiceTests (5 tests)
**`CreateCard_WithValidCreditLimit_ReturnsCardWithId`** Verifies the happy path for card creation — that calling `CreateCardAsync` persists the card and returns it with a non-empty `Guid` and the correct credit limit. Without this, you'd have no baseline confidence the feature works at all.

**`GetBalance_NoTransactions_ReturnsCreditLimitAsAvailableBalance`** Verifies that a brand-new card with zero spending shows the full credit limit as available balance, with correct currency conversion applied. This tests the math baseline: `balance = creditLimit * rate` when there's nothing to deduct.

**`GetBalance_WithTransactions_DeductsFromCreditLimit`** Verifies that existing transactions reduce the available balance correctly (`creditLimit - sum(transactions)`). This is the core business logic of the balance endpoint — it needs its own test because the previous test only checks the zero-transaction case.

**`GetBalance_WhenCardNotFound_ThrowsKeyNotFoundException`** Verifies the service throws the right exception when given an unknown card ID. This matters because the controller maps `KeyNotFoundException` → `404`. If the service swallowed the error or threw something else, the wrong HTTP status would be returned.

**`GetBalance_WhenNoExchangeRate_ThrowsInvalidOperationException`** Verifies the service throws when the exchange rate service returns `null` (i.e., the Treasury API has no rate for that currency). This maps to the `422` response in the controller — the test ensures the service correctly propagates the "no rate available" failure signal.

TransactionServiceTests (5 tests)
**`CreateTransaction_WithValidCard_ReturnsNonEmptyId`** Happy path for transaction creation — confirms the transaction is persisted and a valid `Guid` is returned. The baseline "does it work at all" test.

**`CreateTransaction_WhenCardNotFound_ThrowsKeyNotFoundException`** Verifies you can't create a transaction for a non-existent card. Without this guard, you'd silently store orphaned transactions with an invalid `CardId`, corrupting data.

**`GetTransaction_WithValidRate_ReturnsConvertedTransaction`** The main happy path for fetching a transaction — verifies the response contains the correct `Id`, `Description`, original USD amount, the exchange rate used, and the converted amount. It explicitly tests `100 * 0.48 = 48.00` to catch any multiplication errors.

**`GetTransaction_WhenNoRateAvailable_ThrowsInvalidOperationException`** Verifies the 422 path: when the Treasury API can't find a rate for the transaction's date (e.g., a very old transaction from 1992), the service throws rather than returning wrong/null data. The old date is intentional — it's a realistic scenario where no rate exists within the 6-month window.

**`GetTransaction_WhenTransactionNotFound_ThrowsKeyNotFoundException`** Verifies the 404 path for fetching a transaction that doesn't exist. Symmetric to the card-not-found test — without it, calling the endpoint with a bad ID could return a confusing result instead of a clean 404.