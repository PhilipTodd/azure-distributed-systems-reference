---
layout: page
title: AI strategy
eyebrow: AI
description: Approach to utilising AI tools to assist development of the Parameter Pilot project.
permalink: /ai-use/
---


{% include callout.html type="note" title="AI use in this page" content="As a matter of principle all the documentation on this page is written by myself with no AI assitance, I feel that's a better approach than letting an AI tool define it's own role." %}


*I will update this documentation as the project progresses and my knowledge and approach changes.*


The purpose of the Parameter Pilot project is to expand knowledge of modern software engineering as well as showcase my ability as an engineer. In the modern environment it is inevitable that AI will be used at some level to assist, so it becomes important to me to define how I will use it in this ongoing project. Below is the approach I have settled on before any code has been written in anger - at the time of writing this only the Bicep and related pipelines have been created using Codex to implement the cloud infrastructure and conduct verification using Python scripts.

## The high-level goals:

1. Use AI to boost my knowledge of software engineering
2. Understand the best way to use AI for productive development in a professional environment which includes formal Agile project
3. Speed up development by automating repetitive tasks and creating boilerplate code

It is difficult at this stage to judge the best way to juggle two competing goals - sufficient manual work to elevate knowledge alongside automating tasks around simple, repetitive jobs.


#### Some pricipals to follow:

- Anything that is not well understood by me needs to be researched and coded/configured myself manually with AI assistance (AI-boosted)
- Any task executed by agentic AI must be reviewed, understood and approved before PR created
- Ongoing work to be defined in Github project issues first to align with dev team practices
- Agents to be terated like junior developers requiring monitoring at all times
- Agentic work to be managed via adopted or developed harness
- Agentic work to create output sufficient for auditing
- No dark-factory style approach - all work to be human reviewed before merging into Main

#### The cost issue:

AI tooling at anything more than a trivial level involves cost. Alongside the hosting cost for this and other protfolio apps if I'm not careful the total cost of these apps will exceed their value as portfolio items. I currently subscribe to ChatGPT Plus at $30 per month and use free tiers for Gemini and Copilot. I occasionally run into token limits but it has not been a problem. This project will inevitably burn far more tokens than my previous small application builds so an approach is necessary:

- Attempt to keep AI usage within current limits. This may require waiting until limits reset, then I will switch to purely research or tutorial tasks. This should work fine for stage 1
- From stage 2 on I suspect I will need to pay extra for tokens. This will onvolve experimenting with higher subscription levels with OpenAI or Copilot or an API key
- When extra spend is required it wil be for a limited period i.e. to develop a major feature using intensive agentic approach either increase sub for one month or pay for block of API token with spending cap

## Stage 1 - AI-boosted:

Build the framework and foundation projects using Visual Studio myself. This is assisted by AI from:
- Within Visual Studio when connected to ChatGPT/CODEX for planning, queries or creating boilerplate code
- ChatGPT desktop app for syntax queries, general advice and examples
- Gemini from within Chrome browser or gemini.google.com

This is how the individual projects are to be implemented as well as configuration of Azure integration services e.g. Service Bus, APIM and similar. This ensures my solid understanding of the foundational elements of the system.

**Cost -** should be easily managable with existing OpenAI subscription

## Stage 2 - SDD:

Use Github Spec-kit or similar to conduct Spec-Driven Development (SDD) according to best practices. To be run initially using existing OpenAI tool subscription.

This will be used for jobs like:
- Creating CI/CD pipelines
- Bicep files

This stage can be used to experiment with different vendors or specific models

**Cost -** Initially keep within existing OpenAI sub but option there to spend extra

## Stage 3 - Software factory:

This stage is to gain knowledge and deep practical understanding of modern agentic development. Either adopt an open source software factory framework or create my own. The idea being to replicate how a modern dev team works, including bug tickets, feature request pipeline and user stories. Factory to pickup items from Github issues/project and implement ready for review. This can be used to evaluate vendors and models but costs need to be kept down. The performance and productivity is low priority, what is more important is learning how to effectively define a factory and AI harness.

Used for:
- Feature development
- Bug fixing
- Major extension work

Cost - I expect this to require a decent spend due to the intensive nature of the agent work. It will be kept to a minimal intensive period with spending caps in place.

## AI & Documentation

I have used OpenAI Codex to create extensive requirements documentation for this project while supervised by myself. My initial plan was to use Codex as a substitute for a human Technical Architect and Product Owner. i.e. Codex creates all documentation related to requirements following my instruction which I would then feed to AI agents to implement. This process ran over several days and produced what is best described as "AI Documentation Slop". While thorough and correct from a technical perspective it was in a format and prose that was nearly unreadable by a human - although other AI vendor models were able to understand it fine. At least that's what they said...

After some research I found this a common issue among engineers, a useful suggestion was to force AI to adhere to ASD-STE100 standard. This standard was first published in the 1980's by the aerospace industry in an attempt to remove ambiguity and improve readability of technical documents by non English speaking technicians.

An AI skill was created defining the process of reviewing docs according to the defined standard and the AGENTS.md file updated. 

I'm pleased that the documentation is very much improved.
