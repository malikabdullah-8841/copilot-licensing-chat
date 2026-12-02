# Assessment Answers

All seven questions were asked through this chatbot (the local web UI at http://localhost:5080, backed by `POST /api/chat`) in one conversation, in the order below. The answers are copied exactly as the chatbot returned them.

- Date: 2 December 2026
- Session id: `ab89d2b561444375bd20eed8c37d2551` (shown at the top right of the chat page in the screenshot and recording)
- Chat model: Azure OpenAI `gpt-4.1-mini` (temperature 0)
- Embedding model: Azure OpenAI `text-embedding-3-small` (1536 dimensions)
- Vector store: local Qdrant, collection `copilot-studio-licensing-guide` (19 pages, 38 chunks)
- Citations like `[p. 11]` refer to page numbers in `data/Microsoft-Copilot-Studio-Licensing-Guide.pdf`
- Verification: `docs/chatbot-screenshot.png` and `docs/chatbot-recording.mp4` show this session running locally

---

## Question 1

> According to the licensing guide, what is a Copilot Credit, and what factors determine how many Copilot Credits are consumed when an agent responds to a prompt or performs a task?

**Chatbot answer:**

- A Copilot Credit is a measure of the time and effort required for a Copilot Studio agent to retrieve information, respond to prompts, and perform tasks including executing workflows and invoking AI tools and custom skills [p. 4, 5].
- The number of Copilot Credits consumed depends on the complexity of the task performed by the agent [p. 11].
- For voice agents, Copilot Credits consumption is based on the total call length, calculated to the nearest second, and the configured voice orchestration [p. 4, 5].
- Copilot Credits are pooled at the tenant level, and total consumption is the sum across all supported experiences [p. 11].

---

## Question 2

> How many Copilot Credits are included in a single Copilot Studio Copilot Credit pack, and what is its monthly price? Additionally, in what situation does the guide recommend signing up for the pay-as-you-go meter in addition to credit packs?

**Chatbot answer:**

- A single Copilot Studio Copilot Credit pack includes 25,000 Copilot Credits [p. 13, 14].
- The monthly price for one Copilot Credit pack is $200, billed annually [p. 13].
- The guide recommends signing up for the pay-as-you-go meter in addition to credit packs to ensure business continuity and additional capacity, as Copilot Credit consumption will not be counted against the pay-as-you-go meter until credit packs have been exhausted [p. 13].

---

## Question 3

> List the default Dataverse capacities (Database, File, Log) provided per tenant for Copilot Studio. Briefly explain the purpose of each capacity type.

**Chatbot answer:**

- Default Dataverse capacities per tenant for Copilot Studio are:
  - Database capacity: 15 GB
  - File capacity: 20 GB
  - Log capacity: 2 GB [p. 4]

- Purpose of each capacity type:
  - Database: Stores and manages table definitions and data used in applications [p. 6].
  - File: Stores attachments such as documents, images, videos, PDFs needed in the organization [p. 6].
  - Log: Records table and column data changes over time for auditing, compliance, and governance [p. 6].

---

## Question 4

> Which licenses or pay-as-you-go meters enable Managed Environments in the context of Copilot Studio, and why is this relevant for enterprise governance?

**Chatbot answer:**

- Managed Environments in Copilot Studio are enabled with the following licenses or pay-as-you-go meters:
  - Power Apps and Power Automate standalone User Subscription Licenses (User SLs)
  - Power Pages user subscription capacity packs
  - Copilot Studio tenant license
  - Copilot Studio for Microsoft 365 Copilot license (only for features related to Copilot Studio)
  - Dynamics 365 Premium, Enterprise, Team Members standalone licenses and Dynamics 365 Customer Insights tenant license
  - Power Apps per app, Power Pages and Copilot Studio pay-as-you-go meters [p. 4, 5]

- This is relevant for enterprise governance because Managed Environments provide security and governance controls such as environment routing, data loss prevention (DLP), geographic data residency, and regulatory compliance, ensuring efficient, secure, and compliant use of Copilot Studio agents and resources across the tenant [p. 5, 8].

---

## Question 5

> What is the pricing of the Microsoft Copilot Studio pay-as-you-go Copilot Credit meter, and how is usage measured and billed?

**Chatbot answer:**

- The pricing of the Microsoft Copilot Studio pay-as-you-go Copilot Credit meter is $0.01 per Copilot Credit consumed [p. 11].
- Usage is measured by counting the total number of Copilot Credits consumed by agents during the billing month [p. 11].
- Billing is done in arrears at the end of the billing month based on actual consumption, with no upfront commitment required [p. 11].

---

## Question 6

> Based on your answer to Question 5, compare the pay-as-you-go meter with the Copilot Credit pack subscription model in terms of flexibility and cost predictability.

**Chatbot answer:**

- Flexibility:
  - Pay-as-you-go meter offers high flexibility with no upfront commitment, allowing organizations to scale usage dynamically and pay only for actual Copilot Credits consumed each month [p. 11].
  - Copilot Credit pack subscription requires purchasing a fixed number of credits (25,000 per pack) monthly, billed annually, which may limit flexibility if usage varies significantly [p. 13, 14].
- Cost Predictability:
  - Copilot Credit pack subscription provides more predictable monthly costs ($200 per pack), helping with budgeting when usage is stable or predictable [p. 13].
  - Pay-as-you-go billing is variable and depends on actual consumption, which can lead to fluctuating monthly costs and less predictability [p. 11].
- Recommendation:
  - The guide suggests purchasing Copilot Credit packs for anticipated usage and signing up for the pay-as-you-go meter as a backup to ensure business continuity and handle usage spikes beyond the pack limits [p. 13].

---

## Question 7

> What was the first question I asked you in this conversation?

**Chatbot answer:**

The first question you asked was: "According to the licensing guide, what is a Copilot Credit, and what factors determine how many Copilot Credits are consumed when an agent responds to a prompt or performs a task?"
