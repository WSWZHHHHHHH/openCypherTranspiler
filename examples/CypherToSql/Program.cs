using System;
using System.Collections.Generic;
using System.Linq;
using openCypherTranspiler.Common.GraphSchema;
using openCypherTranspiler.LogicalPlanner;
using openCypherTranspiler.openCypherParser;
using openCypherTranspiler.SQLRenderer;

namespace CypherToSql
{
    class DemoGraphSchemaProvider : ISQLDBSchemaProvider
    {
        private static readonly IDictionary<string, NodeSchema> Nodes = new List<NodeSchema>()
        {
            new NodeSchema()
            {
                Name = "device",
                NodeIdProperty = new EntityProperty()
                {
                    PropertyName = "id",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.NodeJoinKey
                },
                Properties = Enumerable.Empty<EntityProperty>().ToList()
            },
            new NodeSchema()
            {
                Name = "tenant",
                NodeIdProperty = new EntityProperty()
                {
                    PropertyName = "id",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.NodeJoinKey
                },
                Properties = Enumerable.Empty<EntityProperty>().ToList()
            },
            new NodeSchema()
            {
                Name = "app",
                NodeIdProperty = new EntityProperty()
                {
                    PropertyName = "id",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.NodeJoinKey
                },
                Properties = new List<EntityProperty>()
                {
                    new EntityProperty()
                    {
                        PropertyName = "AppName",
                        DataType = typeof(string),
                        PropertyType = EntityProperty.PropertyDefinitionType.RegularProperty
                    },
                }
            }
        }.ToDictionary(kv => kv.Name, kv => kv);

        private static readonly IDictionary<string, EdgeSchema> Edges = new List<EdgeSchema>()
        {
            new EdgeSchema()
            {
                Name = "belongsTo",
                SourceNodeId = "device",
                SourceIdProperty = new EntityProperty()
                {
                    PropertyName = "srcid",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.SourceNodeJoinKey
                },
                SinkNodeId = "tenant",
                SinkIdProperty = new EntityProperty()
                {
                    PropertyName = "destid",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.SinkNodeJoinKey
                },
                Properties = Enumerable.Empty<EntityProperty>().ToList()
            },
            new EdgeSchema()
            {
                Name = "runs",
                SourceNodeId = "device",
                SourceIdProperty = new EntityProperty()
                {
                    PropertyName = "srcid",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.SourceNodeJoinKey
                },
                SinkNodeId = "app",
                SinkIdProperty = new EntityProperty()
                {
                    PropertyName = "destid",
                    DataType = typeof(string),
                    PropertyType = EntityProperty.PropertyDefinitionType.SinkNodeJoinKey
                },
                Properties = Enumerable.Empty<EntityProperty>().ToList()
            }
        }.ToDictionary(kv => $"{kv.SourceNodeId}@{kv.Name}@{kv.SinkNodeId}", kv => kv);

        private static readonly IDictionary<string, SQLTableDescriptor> Tables = new List<SQLTableDescriptor>()
        {
            new SQLTableDescriptor() { EntityId = "device", TableOrViewName = "tblDevice" },
            new SQLTableDescriptor() { EntityId = "tenant", TableOrViewName = "tblTenant" },
            new SQLTableDescriptor() { EntityId = "app", TableOrViewName = "tblApp" },
            new SQLTableDescriptor() { EntityId = "device@belongsTo@tenant", TableOrViewName = "tblBelongsTo" },
            new SQLTableDescriptor() { EntityId = "device@runs@app", TableOrViewName = "tblRuns" },
        }.ToDictionary(kv => kv.EntityId, kv => kv);

        public NodeSchema GetNodeDefinition(string nodeName) => Nodes[nodeName];

        public EdgeSchema GetEdgeDefinition(string edgeVerb, string fromNodeName, string toNodeName)
            => Edges[$"{fromNodeName}@{edgeVerb}@{toNodeName}"];

        public SQLTableDescriptor GetSQLTableDescriptors(string entityId) => Tables[entityId];
    }

    class Program
    {
        static void Main(string[] args)
        {
            string cypher;
            if (args.Length > 0)
            {
                cypher = string.Join(" ", args);
            }
            else
            {
                Console.WriteLine("Paste the openCypher query and press Ctrl+Z then Enter to finish:");
                cypher = Console.In.ReadToEnd();
            }

            if (string.IsNullOrWhiteSpace(cypher))
            {
                PrintUsage();
                return;
            }

            Console.WriteLine("Input openCypher Query:");
            Console.WriteLine(cypher);

            try
            {
                var graphDef = new DemoGraphSchemaProvider();
                var parser = new OpenCypherParser();
                var queryNode = parser.Parse(cypher);
                var plan = LogicalPlan.ProcessQueryTree(queryNode, graphDef);
                var sqlRender = new SQLRenderer(graphDef);
                var tSql = sqlRender.RenderPlan(plan);

                Console.WriteLine();
                Console.WriteLine("Output T-SQL Query:");
                Console.WriteLine(tSql);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("Transpilation failed: " + ex.Message);
                PrintUsage();
            }
        }

        static void PrintUsage()
        {
            Console.WriteLine();
            Console.WriteLine("Usage: CypherToSql \"<openCypher query>\"");
            Console.WriteLine("Example: CypherToSql \"MATCH (d:device)-[:belongsTo]->(t:tenant) RETURN t.id\"");
            Console.WriteLine();
            Console.WriteLine("Built-in graph schema:");
            Console.WriteLine("  Nodes: device(id), tenant(id), app(id, AppName)");
            Console.WriteLine("  Edges: belongsTo (device->tenant), runs (device->app)");
            Console.WriteLine("  Tables: tblDevice, tblTenant, tblApp, tblBelongsTo, tblRuns");
        }
    }
}