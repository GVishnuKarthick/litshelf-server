# Testing Guide for Book Library API

This guide shows you how to test all POST and PUT endpoints in the Book Library API.

## Prerequisites

1. **Start the API Server**
   ```bash
   cd BookLibraryApp/backend/BookLibraryApi
   dotnet run
   ```
   The API will be available at: `http://localhost:5175`

2. **Ensure MySQL Database is Running**
   - Make sure your MySQL server is running
   - Database connection string is in `appsettings.json`

---

## Method 1: Using VS Code REST Client (Recommended)

### Step 1: Install REST Client Extension
1. Open VS Code
2. Go to Extensions (Cmd+Shift+X on Mac, Ctrl+Shift+X on Windows)
3. Search for "REST Client" by Huachao Mao
4. Install it

### Step 2: Open the HTTP File
1. Open `BookLibraryApi.http` in VS Code
2. You'll see a "Send Request" button above each request

### Step 3: Test in Order

#### 1. Sign Up (Create User)
- Click "Send Request" above the signup request
- You should get a response like: `{"message":"User created","userId":"..."}`
- Copy the `userId` if needed

#### 2. Login (Get JWT Token)
- Click "Send Request" above the login request
- Response will be: `{"token":"eyJhbGc...","userId":"..."}`
- **IMPORTANT**: Copy the `token` value
- Update line 5 in the HTTP file:
  ```
  @AuthToken = eyJhbGc... (paste your token here)
  ```

#### 3. Add a Book
- Click "Send Request" above "POST - Add a Book"
- Response will show the created book
- Copy the `id` from response and update `@BookId` if needed

#### 4. Create Reading List
- Click "Send Request" above "POST - Create Reading List"
- Response will show the created list with an `id`
- Copy the `id` and update `@ReadingListId` on line 8

#### 5. Add Item to Reading List
- Click "Send Request" above "POST - Add Item to Reading List"
- Response will show the created item with an `id`
- Copy the `id` and update `@ReadingListItemId` on line 9

#### 6. Update Progress (PUT)
- Click "Send Request" above "PUT - Update Reading Progress"
- Response will show the updated item with new progress

#### 7. Add Review
- Click "Send Request" above "POST - Add Review"
- Response will show the created review

---

## Method 2: Using cURL (Terminal/Command Line)

### Step 1: Sign Up
```bash
curl -X POST http://localhost:5175/api/auth/signup \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "Test@123456"
  }'
```

### Step 2: Login (Get Token)
```bash
curl -X POST http://localhost:5175/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "Test@123456"
  }'
```

**Save the token from the response!** Example response:
```json
{"token":"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...","userId":"..."}
```

### Step 3: Add a Book (Replace YOUR_TOKEN with actual token)
```bash
curl -X POST http://localhost:5175/api/books/add \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "id": "test-book-123",
    "title": "Test Book Title",
    "author": "Test Author",
    "description": "This is a test book description",
    "coverUrl": "https://example.com/cover.jpg"
  }'
```

### Step 4: Create Reading List
```bash
curl -X POST http://localhost:5175/api/readinglists \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "name": "My To-Read List"
  }'
```

**Save the `id` from response!** You'll need it for the next step.

### Step 5: Add Item to Reading List (Replace READING_LIST_ID)
```bash
curl -X POST http://localhost:5175/api/readinglists/item \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "readingListId": READING_LIST_ID,
    "bookId": "test-book-123",
    "progress": 0,
    "reminderEnabled": false
  }'
```

**Save the `id` from response!** You'll need it for the PUT request.

### Step 6: Update Progress (PUT) - Replace ITEM_ID
```bash
curl -X PUT http://localhost:5175/api/readinglists/progress/ITEM_ID \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "progress": 50
  }'
```

### Step 7: Add Review
```bash
curl -X POST http://localhost:5175/api/reviews \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "bookId": "test-book-123",
    "rating": 5,
    "comment": "This is an excellent book! Highly recommended."
  }'
```

---

## Method 3: Using Postman

### Step 1: Create a Collection
1. Open Postman
2. Create a new Collection: "Book Library API"

### Step 2: Set Collection Variables
1. Click on the collection → Variables tab
2. Add variables:
   - `baseUrl`: `http://localhost:5175`
   - `token`: (leave empty, will be set after login)
   - `bookId`: `test-book-123`
   - `readingListId`: (leave empty)
   - `readingListItemId`: (leave empty)

### Step 3: Create Requests

#### 1. Sign Up
- Method: `POST`
- URL: `{{baseUrl}}/api/auth/signup`
- Body (raw JSON):
  ```json
  {
    "email": "test@example.com",
    "password": "Test@123456"
  }
  ```

#### 2. Login
- Method: `POST`
- URL: `{{baseUrl}}/api/auth/login`
- Body (raw JSON):
  ```json
  {
    "email": "test@example.com",
    "password": "Test@123456"
  }
  ```
- **Tests Tab** (to auto-save token):
  ```javascript
  var jsonData = pm.response.json();
  pm.collectionVariables.set("token", jsonData.token);
  ```

#### 3. Add Book
- Method: `POST`
- URL: `{{baseUrl}}/api/books/add`
- Headers: `Authorization: Bearer {{token}}`
- Body (raw JSON):
  ```json
  {
    "id": "{{bookId}}",
    "title": "Test Book Title",
    "author": "Test Author",
    "description": "This is a test book description",
    "coverUrl": "https://example.com/cover.jpg"
  }
  ```

#### 4. Create Reading List
- Method: `POST`
- URL: `{{baseUrl}}/api/readinglists`
- Headers: `Authorization: Bearer {{token}}`
- Body (raw JSON):
  ```json
  {
    "name": "My To-Read List"
  }
  ```
- **Tests Tab** (to auto-save reading list ID):
  ```javascript
  var jsonData = pm.response.json();
  pm.collectionVariables.set("readingListId", jsonData.id);
  ```

#### 5. Add Item to Reading List
- Method: `POST`
- URL: `{{baseUrl}}/api/readinglists/item`
- Headers: `Authorization: Bearer {{token}}`
- Body (raw JSON):
  ```json
  {
    "readingListId": {{readingListId}},
    "bookId": "{{bookId}}",
    "progress": 0,
    "reminderEnabled": false
  }
  ```
- **Tests Tab** (to auto-save item ID):
  ```javascript
  var jsonData = pm.response.json();
  pm.collectionVariables.set("readingListItemId", jsonData.id);
  ```

#### 6. Update Progress (PUT)
- Method: `PUT`
- URL: `{{baseUrl}}/api/readinglists/progress/{{readingListItemId}}`
- Headers: `Authorization: Bearer {{token}}`
- Body (raw JSON):
  ```json
  {
    "progress": 50
  }
  ```

#### 7. Add Review
- Method: `POST`
- URL: `{{baseUrl}}/api/reviews`
- Headers: `Authorization: Bearer {{token}}`
- Body (raw JSON):
  ```json
  {
    "bookId": "{{bookId}}",
    "rating": 5,
    "comment": "This is an excellent book! Highly recommended."
  }
  ```

---

## Quick Test Script (All-in-One)

Save this as `test-api.sh` and run it:

```bash
#!/bin/bash

BASE_URL="http://localhost:5175"

echo "1. Signing up..."
SIGNUP_RESPONSE=$(curl -s -X POST $BASE_URL/api/auth/signup \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test@123456"}')
echo $SIGNUP_RESPONSE

echo -e "\n2. Logging in..."
LOGIN_RESPONSE=$(curl -s -X POST $BASE_URL/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test@123456"}')
TOKEN=$(echo $LOGIN_RESPONSE | grep -o '"token":"[^"]*' | cut -d'"' -f4)
echo "Token: $TOKEN"

echo -e "\n3. Adding a book..."
curl -s -X POST $BASE_URL/api/books/add \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"id":"test-book-123","title":"Test Book","author":"Test Author","description":"Test","coverUrl":""}'

echo -e "\n4. Creating reading list..."
LIST_RESPONSE=$(curl -s -X POST $BASE_URL/api/readinglists \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"name":"My List"}')
LIST_ID=$(echo $LIST_RESPONSE | grep -o '"id":[0-9]*' | cut -d':' -f2)
echo "List ID: $LIST_ID"

echo -e "\n5. Adding item to list..."
ITEM_RESPONSE=$(curl -s -X POST $BASE_URL/api/readinglists/item \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d "{\"readingListId\":$LIST_ID,\"bookId\":\"test-book-123\",\"progress\":0,\"reminderEnabled\":false}")
ITEM_ID=$(echo $ITEM_RESPONSE | grep -o '"id":[0-9]*' | cut -d':' -f2)
echo "Item ID: $ITEM_ID"

echo -e "\n6. Updating progress (PUT)..."
curl -s -X PUT $BASE_URL/api/readinglists/progress/$ITEM_ID \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"progress":75}'

echo -e "\n7. Adding review..."
curl -s -X POST $BASE_URL/api/reviews \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"bookId":"test-book-123","rating":5,"comment":"Great book!"}'

echo -e "\n\n✅ All tests completed!"
```

Make it executable and run:
```bash
chmod +x test-api.sh
./test-api.sh
```

---

## Expected Responses

### Successful Responses:
- **Sign Up**: `200 OK` - `{"message":"User created","userId":"..."}`
- **Login**: `200 OK` - `{"token":"...","userId":"..."}`
- **Add Book**: `200 OK` - Book object
- **Create List**: `200 OK` - Reading list object with `id`
- **Add Item**: `200 OK` - Reading list item object with `id`
- **Update Progress**: `200 OK` - Updated item object
- **Add Review**: `200 OK` - Review object

### Error Responses:
- **400 Bad Request**: Invalid input data
- **401 Unauthorized**: Missing or invalid token
- **404 Not Found**: Resource not found
- **409 Conflict**: Duplicate resource (e.g., duplicate review)

---

## Troubleshooting

1. **"Connection refused"**: Make sure the API server is running (`dotnet run`)
2. **"401 Unauthorized"**: Check that you're using a valid JWT token from login
3. **"404 Not Found"**: Verify the endpoint URL is correct
4. **"500 Internal Server Error"**: Check database connection and server logs
5. **Database errors**: Ensure MySQL is running and connection string is correct

---

## Testing Error Scenarios

The HTTP file also includes error test cases:
- Missing required fields
- Invalid data types
- Out of range values
- Duplicate resources

Run these to verify error handling works correctly!
