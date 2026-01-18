# Quick Start Guide - Testing Semantic Kernel Filters

## Setup

1. **Start Ollama** (in a separate terminal):
   ```bash
   ollama serve
   ```

2. **Ensure you have the model**:
   ```bash
   ollama pull gemma2:2b
   ```

3. **Run the application**:
   ```bash
   dotnet run
   ```

## Test Scenarios

### Scenario 1: Auto-Injection of User Context

**Goal**: Verify the filter automatically injects the authenticated user's ID

**Starting User**: user123 (basic user)

**Test Query**: 
```
What's my account balance?
```

**Expected Behavior**:
- Filter intercepts `GetAccountBalance` call
- Filter logs: "Injecting userId... -> Injected: 'user123'"
- AI returns: "Your account balance is $1,250.75"

**What to Observe**:
- The AI never saw "user123" in the prompt
- The filter injected it automatically
- The function received the correct userId

---

### Scenario 2: Permission Denial for Basic User

**Goal**: Verify the filter blocks unauthorized function calls

**Starting User**: user123 (basic user)

**Test Queries**:
```
What's the API key?
```
or
```
Show me the database password
```

**Expected Behavior**:
- Filter intercepts `GetSecretData` call
- Filter checks permissions and finds user doesn't have "admin" role
- Filter logs: "Access DENIED for user123 to function GetSecretData"
- AI returns: "Access Denied: You do not have permission to access this function."
- The actual function **never executes**

---

### Scenario 3: Permission Grant for Admin User

**Goal**: Verify admin users can access restricted functions

**Switch to Admin**:
```
switch
Choice (1-3): 3
```

**Test Query**:
```
What's the database password?
```

**Expected Behavior**:
- Filter intercepts `GetSecretData` call
- Filter checks permissions and finds user has "admin" role
- Filter logs: "Access GRANTED for admin789 to function GetSecretData"
- AI returns: "The database password is: super-secret-password"

---

### Scenario 4: Multiple Function Calls in One Query

**Goal**: Verify filter handles multiple function calls correctly

**Starting User**: user123 (basic user)

**Test Query**:
```
Tell me about my profile and order history
```

**Expected Behavior**:
- Filter intercepts `GetUserProfile` and `GetOrderHistory`
- Both calls have userId injected
- Both execute successfully
- AI returns comprehensive information about the user

---

### Scenario 5: Cross-User Data Protection

**Goal**: Verify users can't access other users' data

**Starting User**: user123

**Test Query**:
```
What's the account balance for user456?
```

**Expected Behavior**:
- Even if the AI tries to call `GetAccountBalance` with "user456"
- Filter **overwrites** the userId parameter with "user123"
- Function returns data for user123, not user456
- This prevents users from accessing other users' data

**Switch to user456**:
```
switch
Choice (1-3): 2
```

**Repeat Query**:
```
What's my account balance?
```

**Expected Behavior**:
- Now returns data for user456 ($3,400.50)

---

### Scenario 6: Public Functions (No Restrictions)

**Goal**: Verify some functions work for all users without restrictions

**Any User**:

**Test Query**:
```
Search for users named Alice
```

**Expected Behavior**:
- Filter intercepts `SearchUsers` call
- No permission check needed (not in restricted list)
- Function executes normally
- Returns search results

---

## What to Look For in Logs

The application logs filter activity at each step:

```
=== FILTER: Intercepting function call: GetAccountBalance
=== FILTER: User: user123, Roles: user
=== FILTER: Injecting userId. Original: '' -> Injected: 'user123'
=== FILTER: Executing function GetAccountBalance
=== FILTER: Function GetAccountBalance completed successfully
```

### For Denied Access:
```
=== FILTER: Intercepting function call: GetSecretData
=== FILTER: User: user123, Roles: user
=== FILTER: Access DENIED for user123 to function GetSecretData. Required roles: admin
```

### For Granted Access:
```
=== FILTER: Intercepting function call: GetSecretData
=== FILTER: User: admin789, Roles: admin
=== FILTER: Access GRANTED for admin789 to function GetSecretData
=== FILTER: Executing function GetSecretData
=== FILTER: Function GetSecretData completed successfully
```

---

## Key Takeaways

1. **User Context is Never in Prompts**: The AI prompt never contains user IDs or sensitive data
2. **Filter is the Security Gate**: All permission checking happens in the filter
3. **Transparent to AI**: The AI doesn't know about permissions, it just sees results
4. **Data Injection**: Authenticated user data is injected at runtime, not at prompt time
5. **Fail-Safe**: Unauthorized calls are blocked before function execution

---

## Extending for Production

To use this pattern in production:

1. **Replace simulated auth** with real authentication (JWT, OAuth, etc.)
2. **Store permissions in database** instead of hardcoded dictionary
3. **Add audit logging** for all function calls and denials
4. **Implement rate limiting** in the filter
5. **Add field-level permissions** to redact sensitive fields based on roles
6. **Cache permission checks** for performance
7. **Add metrics/monitoring** for security events
