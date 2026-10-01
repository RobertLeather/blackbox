# Black Boxes

## Project Overview

Black boxes is an automated, distributed cyber security testing platform that is capable of carrying out tasks on a daily basis that would normally be subject to an audit.

A secure message broker powers multiple worker agents that then execute security tasks against identified or self-identified targets using at least one instance of Kali Linux running metasploit tools.

## Terms

The following are terms used to describe elements and features of the solution.

|Project|Use|
|-|-|
|bb.web|The Admin website that links to the bb.api to execute it's functionality. It allows the creation of Jobs, reading results and produces reports|
|bb.api|This is the API used by the administration website to initialise tasks, manage packages, licenses, reports, crash reports and more|
|bb.db|This is the mongoDB database that contains the definitions for the tests, temporarily holds the status of current jobs and results|
|bb.db.domain|Shared C# Class library of shared objects within the project|
|bb.agent|This is the agent that takes the Job that has been taken off the queue and executes the tasks that are contained within it. A security Job might contain one of main commands in sequence. It put the results of the execution into the bb.db (temporarily) and passes back success or failure down the relevant queue.|
|bb.kali|Is a single instance of a Kali linux instance setup with Metasploit and other security tools installed
|bb.queue|Shared class library used to manage the messages on and off the queue.|
|bb.queue.server|Contains the Dockerfile definition for the RabbitMQ server|
|bb.test|Contains the Unit tests for the whole process|

## Database Definitions

|Record|Use|
|-|-|
|Task|The task is the definition of the job that can be executed. It is the header for the particular process. So this could be a scan of ports to test vulnerabilities of a scan of a wordpress website to identify issues|
|TaskStep|Is the individual steps required to the complete the tasks and this is merely a template which may need elements populating by the person establishing the job.|

## Queue Object Definition

The Job object is will be handled as a JSon object. Before transit it will be compressed and encrypted.

|Queue Elements|Use|
|-|-|
|Job|Is the job being placed on the Queue, it says who kicked it off, when and eventually will have a status attached to it. The Job includes a list of JobSteps within a list|
|JobStep|Is the step for each job and is essentially the parameters being passed to the command being executed in the TaskStep definition. This allows a TaskStep to be executed multiple times with different values|