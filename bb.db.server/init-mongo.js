const dbName = process.env.MONGO_INITDB_DATABASE || 'bbapi';
const adminDb = db.getSiblingDB('admin');
const appDb = db.getSiblingDB(dbName);

// Drop and recreate the usertable collection
appDb.usertable.drop();
appDb.createCollection('usertable');

appDb.usertable.insertMany([
  {
    firstName: 'Alice',
    lastName: 'Johnson',
    email: 'alice@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    firstName: 'Bob',
    lastName: 'Smith',
    email: 'bob@example.com',
    isActive: true,
    createdAt: new Date()
  },
  {
    firstName: 'Charlie',
    lastName: 'Brown',
    email: 'charlie@example.com',
    isActive: false,
    createdAt: new Date()
  }
]);

appDb.usertable.createIndex({ email: 1 }, { unique: true });

// Drop and recreate the tasktable collection
appDb.tasktable.drop();
appDb.createCollection('tasktable');

appDb.tasktable.insertMany([
  {
    taskId: '5FCEEFF4-A1C1-4B8C-810F-2AFFC95BFC22',
    title:  'Test task.'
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
    title: 'Test task step.'
  }
]);

appDb.tasksteptable.createIndex({ taskStepId: 1 }, { unique: true });

