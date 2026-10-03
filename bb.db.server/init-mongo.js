const dbName = process.env.MONGO_INITDB_DATABASE || 'bbdb';
const adminDb = db.getSiblingDB('admin');
const appDb = db.getSiblingDB(dbName);

// Drop and recreate the usertable collection
appDb.usertable.drop();
appDb.createCollection('usertable');

appDb.usertable.insertMany([
  {
    id: 'A1111111-1111-1111-1111-111111111111',
    firstName: 'Alice',
    lastName: 'Johnson',
    email: 'alice@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    id: 'B2222222-2222-2222-2222-222222222222',
    firstName: 'Bob',
    lastName: 'Smith',
    email: 'bob@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    id: 'C3333333-3333-3333-3333-333333333333',
    firstName: 'Charlie',
    lastName: 'Brown',
    email: 'charlie@example.com',
    isActive: false,
    createdAt: new Date()
  }
]);

appDb.usertable.createIndex({ email: 1 }, { unique: true });
appDb.usertable.createIndex({ id: 1 }, { unique: true });

// Drop and recreate the tasktable collection
appDb.tasktable.drop();
appDb.createCollection('tasktable');

appDb.tasktable.insertMany([
  {
    taskId: '5FCEEFF4-A1C1-4B8C-810F-2AFFC95BFC22',
    title: 'Smoke test task',
    description: 'Runs a harmless command on Kali for the PoC pipeline.'
  }
]);

appDb.tasktable.createIndex({ taskId: 1 }, { unique: true });

// Drop and recreate the tasksteptable collection
appDb.tasksteptable.drop();
appDb.createCollection('tasksteptable');

appDb.tasksteptable.insertMany([
  {
    taskStepId: '2D87D33F-A7E6-4FB0-ABA0-61396C723284',
    taskId: '5FCEEFF4-A1C1-4B8C-810F-2AFFC95BFC22',
    stepNumber: 1,
    title: 'Echo greeting',
    description: 'Verifies SSH execution on Kali.',
    command: 'echo "blackbox-poc:$GREETING"',
    environmentVariables: [
      { name: 'GREETING', value: 'hello' }
    ]
  }
]);

appDb.tasksteptable.createIndex({ taskStepId: 1 }, { unique: true });

appDb.jobtable.drop();
appDb.createCollection('jobtable');
appDb.jobtable.createIndex({ id: 1 }, { unique: true });

appDb.jobresulttable.drop();
appDb.createCollection('jobresulttable');
appDb.jobresulttable.createIndex({ id: 1 }, { unique: true });
appDb.jobresulttable.createIndex({ jobId: 1 });

appDb.joberrortable.drop();
appDb.createCollection('joberrortable');
appDb.joberrortable.createIndex({ id: 1 }, { unique: true });
appDb.joberrortable.createIndex({ jobId: 1 });
