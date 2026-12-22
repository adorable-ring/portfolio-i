# Technical Assessment (WEX Software Engineer)

## What is this?

This is a backend application you can access through a Swagger UI. You can:
- Create a Card with a credit limit
- Store a Transaction purchase, given an existing Card
- Retrieve a Transaction purchase in a specified currency, given an existing Card
- Retrieve the Available Balance of a Card, in a specified currency 
This application handles mock-data, does not handle real assets and is for the technical assessment for the WEX Software Engineer role.
## How to run the application

Pre-requisites:
- Install Docker
	- Link to install: https://docs.docker.com/engine/install/
- Install .NET SDK
	- Link to install: https://dotnet.microsoft.com/en-us/download

How to run this application:
1. Clone this repository
	- https://github.com/adorable-ring/cardie.git
2. Enter repository root directory
	- /Cardie
3. Run Docker
4. Run command:
	- docker compose up --build
5. Enter url:
	- http://localhost:8080/swagger

## How to run the tests for the application

Pre-requisites:
- Docker is running

Steps:
1. Enter repository root directory
    - /Cardie
2. Run command:
    - dotnet test

Note: to see an explanation of what each test is testing, see /Cardie.Tests/ExplainTests.md

## How to create a card with a credit limit

Pre-requisites:

Steps:
1. Open 'POST /cards' 
2. Click 'Try it out'
3. Update and make request to server
	
    3.1 Update creditLimit value from 0 to 2134
	
    3.2. Click 'Execute'
4. Verify Server Response
	
    4.1. Server Response Code: 201
	
    4.2. Response Body contains id with id value and creditLimit set at 2134. This id is a cardId.
## How to store a transaction on an existing card

Pre-requisites:
- Have the value of an id of an existing card 

Steps:
1. Open 'POST /cards/{cardId}/transactions'
2. Click 'Try it out'
3. Update and make request to server
	
    3.1. Enter an existing cardId (value of id from 'POST /cards' response body)
	
    3.2. Update value for description from 'string' to 'merchant alice', transactionDate from '{current-date}' to '2025-11-19' and amount from 0 to 89 
	
    3.3. Click 'Execute'
4. Verify Server Response
   
    4.1. Server Response Code 201
   
    4.2. Response Body contains id with id value. This id is a transactionId.
## How to retrieve a Transaction in a specific currency

Pre-requisites
- A transaction has been made

Steps: 
1. Open 'GET /transactions/{transactionId}'
2. Click 'Try it out'
3. Add request parameters
    
    3.1. Enter an existing transactionId (value of id from 'POST /cards/{cardId}/transactions')
    
    3.2. Enter a valid-formatted currency (see https://fiscaldata.treasury.gov/datasets/treasury-reporting-rates-exchange/treasury-reporting-rates-of-exchange)
    
    3.3. Click 'Execute'
4. Verify Server Response
    
    4.1. Server Response Code 200
    
    4.2. Response Body contains details of transaction with the specified currency. Details include:
    - id
    - description
    - transactionDate
    - originalAmountUsd
    - exchangeRate
    - convertedAmount
    - targetCurrency  
## How retrieve the available balance of a Card in a specified currency

Pre-requisites
- Have the value of an id of an existing card 

Steps: 
1. Open 'GET /cards/{id}/balance
2. Click 'Try it out'
3. Add request parameters

    3.1. Enter an existing id (value of id from POST /cards)

    3.2. Enter a valid-formatted currency (see https://fiscaldata.treasury.gov/datasets/treasury-reporting-rates-exchange/treasury-reporting-rates-of-exchange)

    3.3. Click 'Execute'
4. Verify Server Response

    4.1. Server Response Code 200

    4.2. Response Body contains details of Card balance with the specified currency. Details include:
    - cardId
    - creditLimit
    - totalTransactions
    - availableBalanceUsd
    - exchangeRate
    - convertedBalance
    - targetCurrency

## Git Subtree

This directory is a git subtree, tracked on its own `cardie` branch of the `origin` remote (portfolio-i). To push and pull changes to/from that branch:

```
git subtree push --prefix=cardie origin cardie
git subtree pull --prefix=cardie origin cardie
```
