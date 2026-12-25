---
title: "Main concepts"
description: "The words API Foundry uses: contract, example, proposal, origin, team space, gap, workflow."
sidebar_position: 2
---

# Main concepts

A few words come back on every page. Here they are, in the order you meet them.

## Contract

The OpenAPI document of an API. API Foundry reads it from Microcks, from a Git repository, or from a file you give.

## Example

A request and its expected response, with real-looking values. Microcks serves it as a mock and uses it in its tests.
API Foundry writes examples in the `APIExamples` format of Microcks.

## Proposal

What API Foundry prepares and submits to you: examples, a contract, a correction. **Nothing leaves before you have
decided**: accept, edit or reject. It then leaves as a pull request or a ZIP.

![The review of three examples: the technique of each one, the origin of its values, and the reason for the selected one](../../../readme/examples.png)

## Origin

Each value says where it comes from: the contract, a Gherkin scenario, a team dictionary, the traffic, a generator. In
the picture above, these are the labels of the column **Value origins**.
[Where a value comes from](../explanations/where-a-value-comes-from.md) explains their order.

## Team space

The place of one team: its contracts, its proposals, its decisions. Its settings and its business values live in the
folder [`.foundry/`](../references/team-folder.md) of the team's repository.

## Seed

A value the team chooses once. With the same contract, the same dictionaries and the same seed, a generation gives the
same files.

## Traffic and gaps

API Foundry can receive the OpenTelemetry traces of a test environment. A **gap** is a difference between a contract
and that traffic: an undeclared field, a value outside its enumeration. The team says who is right.

## Workflow

Several calls that follow one another, such as open a case then decide. API Foundry describes them with the Arazzo
standard.

## Next steps

- [Getting started](../tutorials/getting-started.md)
