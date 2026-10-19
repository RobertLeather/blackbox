const dbName = process.env.MONGO_INITDB_DATABASE || 'bbdb';
const adminDb = db.getSiblingDB('admin');
const appDb = db.getSiblingDB(dbName);

// Drop and recreate the usertable collection
appDb.usertable.drop();
appDb.createCollection('usertable');

// Guid strings are lowercase so they match GuidSerializer(BsonType.String) queries from .NET.
appDb.usertable.insertMany([
  {
    id: 'a1111111-1111-1111-1111-111111111111',
    firstName: 'Alice',
    lastName: 'Johnson',
    email: 'alice@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    id: 'b2222222-2222-2222-2222-222222222222',
    firstName: 'Bob',
    lastName: 'Smith',
    email: 'bob@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    id: 'c3333333-3333-3333-3333-333333333333',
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
    taskId: '5fceeff4-a1c1-4b8c-810f-2affc95bfc22',
    title: 'Smoke test task',
    description: 'Runs a harmless command on Kali for the PoC pipeline.',
    version: '1.0.0'
  }
]);

// One working copy per TaskId; Version is updated in place when the catalog syncs a newer blueprint.
appDb.tasktable.createIndex({ taskId: 1 }, { unique: true });
appDb.tasktable.createIndex({ version: 1 });

// Drop and recreate the tasksteptable collection
appDb.tasksteptable.drop();
appDb.createCollection('tasksteptable');

appDb.tasksteptable.insertMany([
  {
    taskStepId: '2d87d33f-a7e6-4fb0-aba0-61396c723284',
    taskId: '5fceeff4-a1c1-4b8c-810f-2affc95bfc22',
    stepNumber: 1,
    title: 'Echo greeting',
    description: 'Verifies SSH execution on Kali.',
    command: 'echo "blackbox-poc:$GREETING"',
    onFailureAction: 0,
    requeueCount: 0,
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

appDb.packagetable.drop();
appDb.createCollection('packagetable');
appDb.packagetable.insertMany([
  {
    id: 'p1111111-1111-1111-1111-111111111111',
    name: 'nmap-basics',
    version: '1.0.0',
    description: 'Basic network scan package for agents.',
    installCommand: 'echo "install nmap-basics"',
    defaultCommand: 'nmap -sn 127.0.0.1',
    isActive: true,
    createdAt: new Date()
  }
]);
appDb.packagetable.createIndex({ id: 1 }, { unique: true });
appDb.packagetable.createIndex({ name: 1 }, { unique: true });

appDb.licensetable.drop();
appDb.createCollection('licensetable');
appDb.licensetable.insertMany([
  {
    id: 'l1111111-1111-1111-1111-111111111111',
    key: 'BB-DEMO-LICENSE-001',
    productName: 'Black Boxes PoC',
    packageId: 'p1111111-1111-1111-1111-111111111111',
    assignedUserId: 'a1111111-1111-1111-1111-111111111111',
    expiresAt: null,
    isActive: true,
    createdAt: new Date()
  }
]);
appDb.licensetable.createIndex({ id: 1 }, { unique: true });
appDb.licensetable.createIndex({ key: 1 }, { unique: true });

appDb.reporttable.drop();
appDb.createCollection('reporttable');
appDb.reporttable.createIndex({ id: 1 }, { unique: true });
appDb.reporttable.createIndex({ jobId: 1 });

appDb.crashreporttable.drop();
appDb.createCollection('crashreporttable');
appDb.crashreporttable.createIndex({ id: 1 }, { unique: true });
appDb.crashreporttable.createIndex({ jobId: 1 });

appDb.scheduletriggertable.drop();
appDb.createCollection('scheduletriggertable');
appDb.scheduletriggertable.createIndex({ id: 1 }, { unique: true });
appDb.scheduletriggertable.createIndex({ nextRunAt: 1 });
appDb.scheduletriggertable.createIndex({ taskId: 1 });
