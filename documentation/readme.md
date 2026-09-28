# Black Boxes

## Project Overview

Black boxes is an automated, distributed cyber security testing platform that is capable of carrying out tasks on a daily basis that would normally be subject to an audit.

A secure message broker powers multiple worker engines that then execute security tasks against identified or self-identified targets using at least one instance of Kali Linux running metasploit tools.

## Terms

The following are terms used to describe elements and features of the solution.

|Element|Function|
|-|-|
|bb.web|The Admin website that links to the bb.api to execute it's functionality. It allows the creation of Jobs, reading results and produces reports|
|bb.api|This is the API used by the administration website to initialise tasks, manage packages, licenses, reports, crash reports and more|
|bb.db|This is the mongoDB database that contains the definitions for the tests, temporarily holds the status of current jobs and results|
|bb.db.domain|Shared C# Class library of shared objects within the project|
|bb.engine|This is the engine that takes the Job that has been taken off the queue and executes the tasks that are contained within it. A security Job might contain one of main commands in sequence. It put the results of the execution into the bb.db (temporarily) and passes back success or failure down the relevant queue.|
|bb.kali|Is a single instance of a Kali linux instance setup with Metasploit and other security tools installed
|bb.queue|Shared class library used to manage the messages on and off the queue.|
|bb.queue.server|Contains the Dockerfile definition for the RabbitMQ server|
|bb.test|Contains the Unit tests for the whole process|